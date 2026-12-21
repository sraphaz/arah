using Arah.Api.Contracts.Chat;
using Arah.Api.Security;
using Arah.Application.Interfaces;
using Arah.Application.Services;
using Arah.Domain.Chat;
using Arah.Domain.Media;
using Microsoft.AspNetCore.Mvc;

namespace Arah.Api.Controllers;

[ApiController]
[Route("api/v1/chat")]
[Produces("application/json")]
[Tags("Chat")]
public sealed class ChatController : ControllerBase
{
    private readonly CurrentUserAccessor _currentUserAccessor;
    private readonly ChatService _chatService;
    private readonly MediaService _mediaService;
    private readonly IUserRepository? _users;

    public ChatController(
        CurrentUserAccessor currentUserAccessor,
        ChatService chatService,
        MediaService mediaService,
        IUserRepository? users = null)
    {
        _users = users;
        _currentUserAccessor = currentUserAccessor;
        _chatService = chatService;
        _mediaService = mediaService;
    }

    /// <summary>
    /// Abre a conversa direta (DM) com outra pessoa do território, ou devolve a que já existe.
    /// </summary>
    [HttpPost("direct")]
    [ProducesResponseType(typeof(ConversationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ConversationResponse>> OpenDirect(
        [FromBody] OpenDirectConversationRequest request,
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        var result = await _chatService.OpenDirectAsync(
            request.TerritoryId,
            userContext.User.Id,
            request.UserId,
            cancellationToken);
        if (result.IsFailure || result.Value is null)
        {
            return BadRequest(new { error = result.Error });
        }

        return Ok(ToConversationResponse(result.Value));
    }

    /// <summary>Tamanho máximo de uma página da caixa de entrada de DMs.</summary>
    public const int MaxDirectPageSize = 100;

    /// <summary>
    /// Caixa de entrada de conversas diretas do usuário no território (mais recente primeiro),
    /// em páginas. <c>hasMore</c>: há página seguinte; <c>hasUnreadLater</c>: há conversa
    /// não lida nas páginas seguintes. Conversas com quem o usuário bloqueou não aparecem.
    /// </summary>
    [HttpGet("direct")]
    [ProducesResponseType(typeof(ListDirectConversationsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ListDirectConversationsResponse>> ListDirect(
        [FromQuery] Guid territoryId,
        CancellationToken cancellationToken,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        var me = userContext.User.Id;
        var page = await _chatService.ListDirectPageAsync(
            territoryId,
            me,
            pageNumber,
            Math.Clamp(pageSize, 1, MaxDirectPageSize),
            cancellationToken);
        return Ok(new ListDirectConversationsResponse(page.Items
            .Select(i => new DirectConversationResponse(
                i.ConversationId,
                i.OtherUserId,
                i.OtherDisplayName,
                i.LastPreview,
                i.LastMessageAtUtc,
                i.LastSenderUserId == me,
                i.HasUnread))
            .ToList(),
            page.HasMore,
            page.HasUnreadLater));
    }

    [HttpGet("conversations/{conversationId:guid}")]
    [ProducesResponseType(typeof(ConversationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ConversationResponse>> GetConversation(
        [FromRoute] Guid conversationId,
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        var result = await _chatService.GetConversationAsync(conversationId, userContext.User.Id, cancellationToken);
        if (result.IsFailure || result.Value is null)
        {
            if (result.Error == "Forbidden.")
            {
                return Forbid();
            }

            return NotFound();
        }

        return Ok(ToConversationResponse(result.Value));
    }

    [HttpGet("conversations/{conversationId:guid}/messages")]
    [ProducesResponseType(typeof(ListMessagesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ListMessagesResponse>> ListMessages(
        [FromRoute] Guid conversationId,
        [FromQuery] DateTime? beforeCreatedAtUtc,
        [FromQuery] Guid? beforeMessageId,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        var result = await _chatService.ListMessagesAsync(
            conversationId,
            userContext.User.Id,
            beforeCreatedAtUtc,
            beforeMessageId,
            limit,
            cancellationToken);

        if (result.IsFailure || result.Value is null)
        {
            if (result.Error == "Forbidden.")
            {
                return Forbid();
            }

            return BadRequest(new { error = result.Error });
        }

        // Nome de quem enviou: em canais e grupos há várias pessoas na conversa.
        var names = await SenderNamesAsync(result.Value.Select(m => m.SenderUserId), cancellationToken);
        var items = new List<MessageResponse>();
        foreach (var msg in result.Value)
        {
            var mediaUrl = await LoadMediaUrlForMessageAsync(msg.Id, cancellationToken);
            items.Add(ToMessageResponse(msg, mediaUrl, names.GetValueOrDefault(msg.SenderUserId)));
        }
        DateTime? nextAt = null;
        Guid? nextId = null;
        if (items.Count > 0)
        {
            var last = items[^1];
            nextAt = last.CreatedAtUtc;
            nextId = last.Id;
        }

        return Ok(new ListMessagesResponse(conversationId, items, nextAt, nextId));
    }

    [HttpPost("conversations/{conversationId:guid}/messages")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<MessageResponse>> SendMessage(
        [FromRoute] Guid conversationId,
        [FromBody] SendMessageRequest request,
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        var result = await _chatService.SendTextMessageAsync(
            conversationId,
            userContext.User.Id,
            request.Text ?? string.Empty,
            request.MediaId,
            cancellationToken);

        if (result.IsFailure || result.Value is null)
        {
            if (result.Error == "Forbidden.")
            {
                return Forbid();
            }

            return BadRequest(new { error = result.Error });
        }

        var mediaUrl = await LoadMediaUrlForMessageAsync(result.Value.Id, cancellationToken);
        return CreatedAtAction(nameof(ListMessages), new { conversationId }, ToMessageResponse(result.Value, mediaUrl));
    }

    [HttpGet("conversations/{conversationId:guid}/participants")]
    [ProducesResponseType(typeof(ListParticipantsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ListParticipantsResponse>> ListParticipants(
        [FromRoute] Guid conversationId,
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        var result = await _chatService.ListParticipantsAsync(conversationId, userContext.User.Id, cancellationToken);
        if (result.IsFailure || result.Value is null)
        {
            if (result.Error == "Forbidden.")
            {
                return Forbid();
            }

            return BadRequest(new { error = result.Error });
        }

        return Ok(new ListParticipantsResponse(
            conversationId,
            result.Value.Select(ToParticipantResponse).ToList()));
    }

    [HttpPost("conversations/{conversationId:guid}/participants")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> AddParticipant(
        [FromRoute] Guid conversationId,
        [FromBody] AddParticipantRequest request,
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        var result = await _chatService.AddParticipantAsync(
            conversationId,
            userContext.User.Id,
            request.UserId,
            cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error == "Forbidden.")
            {
                return Forbid();
            }

            return BadRequest(new { error = result.Error });
        }

        return NoContent();
    }

    [HttpDelete("conversations/{conversationId:guid}/participants/{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RemoveParticipant(
        [FromRoute] Guid conversationId,
        [FromRoute] Guid userId,
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        var result = await _chatService.RemoveParticipantAsync(
            conversationId,
            userContext.User.Id,
            userId,
            cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error == "Forbidden.")
            {
                return Forbid();
            }

            return BadRequest(new { error = result.Error });
        }

        return NoContent();
    }

    [HttpPost("conversations/{conversationId:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> MarkRead(
        [FromRoute] Guid conversationId,
        [FromBody] MarkReadRequest request,
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserAccessor.GetAsync(Request, cancellationToken);
        if (userContext.Status != TokenStatus.Valid || userContext.User is null)
        {
            return Unauthorized();
        }

        var result = await _chatService.MarkReadAsync(
            conversationId,
            userContext.User.Id,
            request.MessageId,
            cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error == "Forbidden.")
            {
                return Forbid();
            }

            return BadRequest(new { error = result.Error });
        }

        return NoContent();
    }

    private static ConversationResponse ToConversationResponse(ChatConversation c)
    {
        return new ConversationResponse(
            c.Id,
            c.TerritoryId,
            c.Kind.ToString().ToUpperInvariant(),
            c.Status.ToString().ToUpperInvariant(),
            c.Name,
            c.CreatedByUserId,
            c.CreatedAtUtc,
            c.ApprovedByUserId,
            c.ApprovedAtUtc,
            c.LockedByUserId,
            c.LockedAtUtc,
            c.DisabledByUserId,
            c.DisabledAtUtc);
    }

    private async Task<IReadOnlyDictionary<Guid, string>> SenderNamesAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken)
    {
        var ids = userIds.Distinct().ToList();
        if (_users is null || ids.Count == 0) return new Dictionary<Guid, string>();
        var users = await _users.ListByIdsAsync(ids, cancellationToken);
        return users.ToDictionary(u => u.Id, u => u.DisplayName);
    }

    private static MessageResponse ToMessageResponse(ChatMessage m, string? mediaUrl = null, string? senderName = null)
    {
        return new MessageResponse(
            m.Id,
            m.ConversationId,
            m.SenderUserId,
            m.ContentType.ToString().ToUpperInvariant(),
            m.Text,
            m.CreatedAtUtc,
            m.EditedAtUtc,
            mediaUrl,
            mediaUrl != null,
            senderName);
    }

    private async Task<string?> LoadMediaUrlForMessageAsync(Guid messageId, CancellationToken cancellationToken)
    {
        var mediaAssets = await _mediaService.ListMediaByOwnerAsync(MediaOwnerType.ChatMessage, messageId, cancellationToken);
        if (mediaAssets.Count == 0)
        {
            return null;
        }

        // Chat só tem uma mídia por mensagem
        var mediaAsset = mediaAssets[0];
        var urlResult = await _mediaService.GetMediaUrlAsync(mediaAsset.Id, null, cancellationToken);
        return urlResult.IsSuccess ? urlResult.Value : null;
    }

    private static ParticipantResponse ToParticipantResponse(ConversationParticipant p)
    {
        return new ParticipantResponse(
            p.UserId,
            p.Role.ToString().ToUpperInvariant(),
            p.JoinedAtUtc,
            p.LeftAtUtc,
            p.MutedUntilUtc,
            p.LastReadMessageId,
            p.LastReadAtUtc);
    }
}

