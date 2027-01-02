# Changelog - Arah

Todas as mudanças notáveis neste projeto serão documentadas neste arquivo.

O formato é baseado em [Keep a Changelog](https://keepachangelog.com/pt-BR/1.0.0/),
e este projeto adere ao [Semantic Versioning](https://semver.org/lang/pt-BR/).

---

## [Unreleased]

### Adicionado — Projeto avisa quem oferece o que ele precisa (FASE65) (2027-01-01)

- Quando um projeto cadastra uma necessidade, quem tem no território uma oferta aberta parecida recebe "Um projeto precisa do que você oferece". O aviso abre o projeto, e a pessoa decide se contribui.
- Não recebe quem organiza, quem já ajuda no projeto, nem quem bloqueou ou foi bloqueado pela organização. Um aviso por projeto enquanto não for lido, e no máximo 3 por dia somados aos de pedidos que combinam. Desliga em "Mercado, pedidos e projetos que combinam com você".
- Corrigido: tocar em qualquer aviso de projeto abre o projeto. Antes, não abria nada.

### Corrigido — Horários de oferta no modo em memória (FASE65) (2027-01-01)

- No armazenamento em memória (desenvolvimento e testes), trocar os horários de uma oferta confere se ela está aberta na própria gravação, como no Postgres. Uma troca que chegue junto com a exclusão da conta não deixa horários guardados.

### Adicionado — Dias e horários nas ofertas de serviço, no app (FASE65) (2027-01-01)

- Ao oferecer um serviço, a pessoa escolhe os dias e horários em que atende: marca vários dias de uma vez e tira o que não quer. Depois, "Dias e horários" na oferta muda ou tira tudo.
- Quem vê a oferta vê os horários. Ao dizer que tem interesse, tocar num horário preenche o "quando".
- Prints das jornadas: entram a oferta com horários e a tela de mudá-los (59 telas).

### Adicionado — Dias e horários nas ofertas de serviço, na API (FASE65) (2027-01-01)

- Quem oferece um serviço pode dizer em que dias da semana e horários atende (`weeklySlots`, até 14, sem cruzar no mesmo dia). A lista e o detalhe mostram os horários a quem vê a oferta.
- `PUT demands/{demandId}/weekly-slots` troca ou tira os horários com a oferta no ar; só quem publicou.
- Exportar dados traz os horários, e excluir a conta os apaga. Migração aditiva: uma coluna opcional em `demand_offer_terms`.

### Adicionado — Soberania da atenção no site institucional (2027-01-01)

- Nova página pública explicando o ciclo de observação, perfilamento e influência comportamental, quinze famílias de práticas e mecanismos de captura da atenção, com fontes públicas.
- Contrasta o modelo baseado em retenção com os princípios do Arah, distinguindo práticas documentadas, capacidades técnicas e compromissos ainda sujeitos a implementação e auditoria.
- Acesso pelo menu, rodapé, página inicial, Sobre e sitemap. Não altera coleta de dados nem comportamento do app.

### Adicionado — Números do mês para quem vende ou hospeda, no app (FASE67, MP-20) (2027-01-01)

- Minha loja mostra as vendas pagas do mês e quanto somaram. Hospedagem → Hospedar mostra as estadias que começam no mês, as noites ocupadas, o valor combinado e, quando há, os pedidos que esperam resposta.
- Embaixo de cada número vem o do mês passado inteiro. Quem não vende nem hospeda não vê o quadro.
- Prints das jornadas: entram os números da loja e da hospedagem (57 telas).

### Adicionado — Números do mês para quem vende ou hospeda, na API (FASE67, MP-20) (2027-01-01)

- `GET territories/{id}/my-numbers`: para quem tem loja, os pedidos pagos do mês e a soma dos produtos; para quem hospeda, as estadias que começam no mês, as noites ocupadas, o valor combinado e os pedidos que esperam resposta. Vem junto o mês passado inteiro.
- Cada pessoa só recebe os seus números. Nada novo é guardado, e a resposta nunca vai para o cache do BFF.
- O mês vira à meia-noite de Brasília. Pedido estornado não conta; vendas em moedas diferentes não são somadas.

### Segurança — Post aberto pelo link segue as regras do feed (2027-01-01)

- `feed/post-detail` e `feed/post-comments` respondem 404 a quem não veria o post no feed: post só para moradores, oculto ou recusado pela moderação, ou de quem a pessoa bloqueou. Antes, bastava ter o id.
- Quem escreveu o post sempre o abre.

### Segurança — Fotos privadas só abrem para quem pode ver (#720, parte 2) (2027-01-01)

- Fotos do chat, de posts só para moradores e de ofertas num pedido vêm com o endereço da API (`/api/v1/media/{id}`) em vez do link do armazenamento, que abria para quem o tivesse. Quem sai da conversa ou deixa de ser morador não abre mais a foto.
- `GET media/{id}` entrega o arquivo na própria resposta, sem redirecionar para o armazenamento, e aceita pedidos de um trecho (`Range`).
- `GET media/{id}/info` não diz mais o caminho do arquivo no armazenamento (`storageKey` vem vazio).
- O BFF não guarda mais respostas de `media`: cada foto é conferida de novo na API.
- Abrir fotos tem um limite de pedidos à parte, de 300 por minuto por pessoa (`RateLimiting:MediaPermitLimit`), para não gastar o das outras telas.
- Posts públicos, mercado, eventos, hospedagem, projetos e fotos de perfil continuam com o link direto.
- **Ordem em produção**: o app com a parte 1 sai antes desta versão da API. Um app mais antigo não mostra essas fotos. Links antigos que alguém já tenha recebido seguem valendo até vencer; com armazenamento local, não vencem.

### Alterado — O app abre mídia privada com o login (#720, parte 1) (2026-12-31)

- Quando a foto vem com o endereço da API (`/api/v1/media/{id}`), o app a busca com o login de quem está usando e não a grava no disco do aparelho. As outras fotos continuam como estão.
- `GET media/{id}` responde `Cache-Control: no-store`: no navegador, a foto não fica guardada para outra conta abrir.
- A API ainda não manda esse endereço; isso vem na parte 2, que só pode ser publicada depois desta versão do app.
- Prints das jornadas: entra a conversa com foto privada (55 telas).

### Adicionado — Onde está o entregador, no app (FASE21) (2026-12-31)

- Na corrida, o entregador liga "Mostrar onde estou". Começa desligado, envia a cada 15 segundos só com a tela da entrega aberta e o app à vista, e desligar apaga a posição.
- Quem pediu vê o entregador no mapa e a hora da última posição, do aceite à entrega.
- O pedido de permissão de localização no iPhone passa a citar as entregas.
- O site passa a dizer que a localização exata não aparece para ninguém, a não ser que a pessoa escolha mostrar numa entrega.
- Prints das jornadas: entram os dois lados da corrida (54 telas).

### Adicionado — Onde está o entregador, na API (FASE21) (2026-12-31)

- Durante a corrida, o entregador pode mostrar onde está (`PUT deliveries/{id}/courier-location`) e parar quando quiser (`DELETE`). Começa desligado.
- Só quem pediu vê (`GET deliveries/{id}/courier-location`), e só durante a corrida. A lista e o detalhe das entregas não trazem a posição.
- Só a última posição é guardada, com a hora. Ela é apagada ao parar, entregar, desistir, cancelar ou excluir a conta, e entra na exportação de dados do entregador.
- Migração `AddCourierLocation`: três colunas opcionais.

### Adicionado — Compra coletiva de um produto do território, no app (FASE17) (2026-12-31)

- Ao abrir a compra, quem organiza pode escolher um produto de quem produz no território. O nome e a unidade entram só onde ainda não há nada escrito.
- A compra mostra o produto e quem produz, e leva ao detalhe dele no Mercado.
- Na votação do que vem na próxima rodada, enquanto o voto é salvo a dica diz que a votação está sendo atualizada, em vez de "Marque quantos quiser".
- Prints das jornadas: entra a compra ligada a um produto (52 telas).

### Adicionado — Compra coletiva ligada a um produto do território, na API (FASE17) (2026-12-31)

- Ao abrir a compra, quem organiza pode dizer de qual produto do catálogo de produtores ela é (`storeItemId`). Só vale um produto à venda, de uma loja do mesmo território que marcou "produzo aqui".
- A compra mostra o produto e a loja (`product`) enquanto ele está no catálogo. A próxima rodada abre com o mesmo produto.
- Migração `AddGroupBuyStoreItem`: uma coluna opcional. Entra na exportação de dados.

### Adicionado — Produtores do território, no app (FASE17) (2026-12-31)

- Em Mercado, na aba Minha loja, quem produz liga "Produzo aqui", e a loja aparece em Produtores do território.
- A lista de compras coletivas leva a Produtores do território: cada loja que produz aqui, com o que tem à venda. Tocar num produto abre o detalhe dele no Mercado.
- Prints das jornadas: entram os produtores e a marca na loja (51 telas).

### Adicionado — Catálogo de produtores do território, na API (FASE17) (2026-12-31)

- Quem cuida da loja marca ou desmarca "produzo aqui" (`PUT stores/{id}/produces-locally`). Editar a loja não mexe na marca, então um app antigo não a apaga.
- Os membros do território veem o catálogo (`GET stores/producers`): as lojas ativas com a marca e os produtos à venda de cada uma. Quem não é membro recebe a lista vazia. Com o mercado desligado no território, as duas rotas dão 404.
- Migração `AddStoreProducesLocally`: uma coluna com valor padrão. A marca entra na exportação de dados.

### Adicionado — Regras da moeda à vista de todos, no app (FASE22) (2026-12-30)

- Na lista pública de créditos, "Ver as regras da moeda" mostra a qualquer membro o teto do mês e os máximos que valem hoje, e o que a curadoria já mudou: de quanto para quanto, quem mudou e quando.
- Nas listas da carteira, se a atualização falha, o que já estava na tela fica, com o aviso e "Tentar de novo".
- Prints das jornadas: entram as regras da moeda (43 telas).

### Adicionado — Histórico das regras da moeda, na API (FASE22) (2026-12-30)

- Cada ajuste da curadoria na moeda do território (nome, símbolo, teto do mês, máximos e atalhos) fica guardado: o que mudou, de quanto para quanto, quem mudou e quando. Qualquer membro vê (`GET community-wallet/settings/history`).
- Migração `AddCurrencyRulesHistory`: uma tabela nova. O histórico começa nesta versão.

### Adicionado — Caixa comum do território, no app (FASE22) (2026-12-30)

- Carteira → Caixa comum mostra quanto há e tudo o que entrou e saiu. Qualquer membro põe parte do saldo, e o nome de quem contribuiu não aparece.
- A curadoria toca em "Apoiar alguém", escolhe a pessoa e diz quanto e para quê. O aviso de apoio abre a caixa.
- Na carteira, contribuições e apoios têm nome próprio, em vez de aparecer como envio a alguém.
- Ao enviar, dar crédito, pôr na caixa ou apoiar, se a resposta não chega, só dá para repetir o mesmo pedido. Antes, mudar o valor e tentar de novo podia mostrar um valor que não foi o lançado.
- Prints das jornadas: entram a caixa comum, pôr na caixa e apoiar alguém (42 telas).

### Adicionado — Caixa comum do território, na API (FASE22) (2026-12-30)

- Qualquer membro põe parte do saldo na caixa comum (`POST community-wallet/fund/contributions`), e a curadoria usa para apoiar alguém do território, dizendo para quê (`POST community-wallet/fund/allocations`). Nunca para si mesma, e só até o que há na caixa. Quem recebe é avisado (`wallet.fund`).
- Todo membro vê quanto há na caixa (`GET community-wallet/fund`) e o que entrou e saiu (`GET community-wallet/fund/entries`). As saídas dizem quem recebeu, quem liberou e para quê; quem contribuiu não aparece.
- Os movimentos ficam no livro da carteira, sem migração. A caixa não muda quanto existe no território.
- **Ao voltar a API para uma versão anterior**: ela não conhece esses lançamentos e falha ao listar a carteira de quem contribuiu ou recebeu.

### Corrigido — Compra coletiva: contagem da votação legível para quem só lê (FASE17) (2026-12-30)

- Quem não pode votar (quem organizou sem entrar, quem ainda não entrou ou com a compra fechada) vê os itens e a contagem com a cor normal, não mais apagados.

### Adicionado — Compra coletiva: retirada e pedido de entrega, no app (FASE17) (2026-12-29)

- Quem organiza diz onde e quando retirar ao abrir a compra ou no detalhe, também com ela fechada. Só quem organizou e quem entrou veem.
- Com a compra fechada, quem entrou toca em "Pedir para um vizinho trazer" e o pedido de entrega abre com quem procurar e o que levar já preenchidos. O local não vai no pedido, que todo o território vê: a pessoa passa a quem aceitar.
- Na votação do que vem na próxima rodada, os itens escolhidos ganham o sinal de marcado.
- Prints das jornadas: entram a compra fechada com a retirada e o pedido de entrega (39 telas).

### Adicionado — Compra coletiva: onde e quando retirar, na API (FASE17) (2026-12-29)

- Quem organiza diz onde e quando retirar (`pickup`, até 160 letras) ao abrir a compra ou depois, também com ela fechada (`PUT group-buys/{id}/pickup`). Só quem organizou e quem entrou veem.
- Com a compra fechada, quem entrou é avisado quando a retirada é informada ou muda (`groupbuy.pickup`). O aviso não traz o local. A próxima rodada abre com o mesmo texto.
- Migração `AddGroupBuyPickup`: uma coluna opcional. Entra na exportação de dados e sai quando quem organizou exclui a conta.

### Adicionado — Compra coletiva: votação do que vem na próxima rodada, no app (FASE17) (2026-12-29)

- No detalhe de uma compra que se repete, quem organiza toca em "Perguntar o que vem na próxima" e escreve os itens, um por linha. Pode mudar a lista ou tirar a votação.
- Quem entrou marca os itens que quer e vê quantas pessoas escolheram cada um. Quem ainda não entrou vê a contagem.
- A rodada mostra o que vem nela, conforme a votação da anterior.
- Prints das jornadas: entram votar e montar a lista (37 telas).

### Adicionado — Compra coletiva: votação do que vem na próxima rodada, na API (FASE17) (2026-12-29)

- Numa compra que se repete, quem organiza lista de 2 a 10 itens que podem vir na próxima rodada (`PUT group-buys/{id}/next-items`), e quem entrou marca os que quer (`PUT group-buys/{id}/next-items/vote`). Todos veem só a contagem (`nextItems`).
- Ao fechar, a próxima rodada vem com os itens que pelo menos metade de quem votou escolheu ou, se nenhum chegar lá, com os mais votados (`items`). Sem votos, mantém os da atual. A pergunta continua valendo, com a contagem do zero.
- Migração `AddGroupBuyNextItems`: três colunas, com padrão ou opcionais. Itens e o próprio voto entram na exportação de dados.

### Adicionado — Feira de trocas, no app (FASE20) (2026-12-28)

- Ao criar um evento, dá para dizer que é uma feira de trocas. Trocas mostra as próximas feiras e tem o atalho para marcar uma.
- Na feira, quem marcou interesse ou presença conta o que vai levar, e isso aparece embaixo do nome em "Quem vai".
- Prints das jornadas: entram Trocas com as próximas feiras e o detalhe da feira (35 telas).

### Adicionado — Feira de trocas, na API (FASE20) (2026-12-28)

- Um evento pode ser uma feira de trocas (`kind`: `TradeFair`). Continua sendo um evento: data, lugar, presença e cancelamento são os mesmos.
- Quem marca interesse ou presença numa feira pode dizer o que vai levar (`bringing`, até 200 letras). Aparece em quem vai e na exportação de dados, e some ao desistir ou apagar a conta.
- `GET events/trade-fairs` traz as próximas feiras do território, contando a que está acontecendo.
- Migração `AddTradeFairs`: uma coluna em `territory_events`, com padrão, e uma opcional em `event_participations`.

### Adicionado — Compra coletiva que se repete, no app (FASE17) (2026-12-28)

- Ao abrir uma compra, quem organiza diz se ela se repete: toda semana, a cada 2 ou a cada 4 semanas. Com a rodada aberta, pode mudar ou parar no detalhe.
- A lista e o detalhe mostram a repetição. Antes de fechar, a pergunta avisa que a próxima rodada vai abrir. A rodada fechada tem o botão "Ver a próxima rodada".
- Prints das jornadas: entram a lista e o detalhe da compra coletiva (33 telas).

### Adicionado — Compra coletiva que se repete, na API (FASE17) (2026-12-28)

- Quem organiza pode dizer que a compra se repete (`recurrence`: `Weekly`, `Biweekly` ou `EveryFourWeeks`). Ao fechar a rodada, a próxima abre com as mesmas condições e o prazo no mesmo dia da semana (`nextRoundId`). Ninguém entra sozinho: quem participou fica sabendo pelo aviso do fechamento.
- `PUT group-buys/{id}/recurrence` muda ou para a repetição com a rodada aberta. Cancelar encerra a repetição. As fotos não passam para a próxima rodada.
- Migração `AddGroupBuyRecurrence`: duas colunas, com padrão ou opcionais. A repetição entra na exportação de dados.

### Corrigido — Hospedagem: regras da reserva automática mudando no meio de um pedido (FASE18) (2026-12-27)

- O pedido entra aceito ou espera conforme as regras gravadas na hora, e não as lidas pouco antes.
- Duas edições do anúncio ao mesmo tempo: o que uma não manda não desfaz o que a outra acabou de gravar (regras, preços de semana e mês, comodidades).

### Adicionado — Hospedagem: regras da reserva automática, no app (FASE18) (2026-12-27)

- Com a reserva automática ligada, o anúncio ganha as regras, todas opcionais: até quantas noites, dias de antecedência e só para quem tem a identidade verificada.
- O detalhe diz para quem a reserva é automática. Antes de enviar, a pessoa sabe se a estadia já fica confirmada ou se espera a resposta.
- Prints das jornadas: entra o anúncio com as regras (31 telas).

### Adicionado — Hospedagem: regras da reserva automática, na API (FASE18) (2026-12-27)

- Quem hospeda pode dizer quando a reserva automática vale: até quantas noites (`instantMaxNights`), com quantos dias de antecedência (`instantMinNoticeDays`) e só para quem tem a identidade verificada (`instantVerifiedGuestsOnly`). São opcionais; 0 ou false tira; sem o campo, a edição mantém o que estava.
- Com a reserva automática ligada e as datas livres, o pedido que cumpre todas entra aceito. O que não cumpre não é recusado: espera a resposta de quem hospeda.
- Migração `AddStayInstantRules`: três colunas, opcionais ou com padrão.

### Adicionado — Hospedagem: preço para semana e mês, no app (FASE18) (2026-12-27)

- No anúncio, dois campos opcionais: o preço por noite para 7 noites ou mais e para 28 ou mais.
- O detalhe e a reserva mostram esses preços, e o total já sai com o que vale para as noites escolhidas.
- Prints das jornadas: entra o anúncio com os preços (30 telas).

### Adicionado — Hospedagem: preço para semana e mês, na API (FASE18) (2026-12-27)

- Quem hospeda pode dar um preço por noite menor para quem fica 7 noites ou mais e outro para 28 ou mais (`weekNightlyPriceCents` e `monthNightlyPriceCents` ao anunciar e editar). Precisam ser menores que a diária; 0 tira; sem o campo, a edição mantém o que estava.
- O pedido entra com o menor preço que se aplica e o guarda: mudar o anúncio depois não muda o combinado.
- Migração `AddStayLongStayPrices`: duas colunas opcionais. Os preços entram na exportação de dados.

### Adicionado — Hospedagem: avaliações, no app (FASE18) (2026-12-27)

- Quem se hospedou toca em "Avaliar", em Reservas, escolhe de 1 a 5 estrelas e comenta, se quiser. Se o envio falha, o texto continua ali.
- A nota aparece na lista e no detalhe da hospedagem, com os comentários de quem ficou.
- Se uma hospedagem é salva mas o detalhe não recarrega, o marcador fica desligado até a tela mostrar o que ficou gravado.
- Prints das jornadas: entram a avaliação e os comentários (29 telas).

### Adicionado — Hospedagem: avaliações de quem se hospedou, na API (FASE18) (2026-12-27)

- Quem teve a estadia aceita avalia depois da saída, por até 30 dias: nota de 1 a 5 e um comentário opcional, uma vez por estadia (`POST /api/v1/stays/requests/{id}/review`). O pedido diz quando dá para avaliar (`canReview`).
- Quem vê a hospedagem vê a média e quantas avaliações há (`rating`, na lista e no detalhe) e lê os comentários (`GET /api/v1/stays/{id}/reviews`). O que veio de quem a pessoa bloqueou não aparece nem entra na média dela.
- Migração `AddStayReviews`: tabela nova. As avaliações escritas entram na exportação de dados e saem com a conta.

### Corrigido — App: pedido antigo não vai com a conta nova (2026-12-26)

- Se outra pessoa entra no mesmo aparelho enquanto um pedido da conta anterior espera resposta, ele falha em vez de ser refeito com o acesso da conta nova, e não a tira da sessão.
- O log de desenvolvimento do app não mostra mais cabeçalhos nem corpos, que levavam o token, senhas e dados pessoais.

### Adicionado — Hospedagem: salvas, no app (FASE18) (2026-12-26)

- O marcador no detalhe da hospedagem guarda para ver depois, como já é com publicações e produtos. Em Explorar, "Salvas" mostra só as que a pessoa guardou no território.
- Prints das jornadas: entram as salvas (27 telas).

### Adicionado — Hospedagem: favoritas, na API (FASE18) (2026-12-26)

- A pessoa marca uma hospedagem para ver depois (`PUT` e `DELETE /api/v1/stays/{id}/favorite`) e lista as suas no território (`scope=favorites`), a marcada por último primeiro. Só ela sabe: quem hospeda não vê nem conta.
- Hospedagem pausada ou de quem a pessoa bloqueou some da lista e volta quando reaparece.
- Migração `AddStayFavorites`: tabela nova. As favoritas entram na exportação de dados e saem com a conta.

### Corrigido — App abre mesmo sem o Firebase (2026-12-26)

- No navegador, com os scripts do Firebase bloqueados (bloqueador de conteúdo ou rede restrita), o app ficava em tela branca. Agora espera até 5 segundos e abre: o login por e-mail funciona, e o com Google volta quando o Firebase responder.

### Adicionado — Aviso de pedido que combina e evolução do território (FASE67) (2026-12-26)

- Quem tem uma oferta aberta recebe um aviso quando alguém pede algo parecido: até três por dia, sem pessoas bloqueadas, e dá para desligar nas notificações.
- A Visão do território mostra quanto cada número mudou desde o mês passado. Até existir um mês guardado, a tela diz desde quando está medindo.
- Migração `AddTerritoryInsightSnapshots`: contagens mensais por território, sem dados de pessoas.

### Adicionado — Hoje no território, mapa agrupado e boas-vindas (FASE67) (2026-12-26)

- O topo do feed mostra o que acontece agora: alerta em vigor, próximo evento da semana e um projeto que precisa de ajuda. Sem nada, a faixa não aparece.
- No mapa, pontos amontoados viram um número que abre ao tocar. Alertas nunca entram no grupo.
- Na primeira semana, o perfil convida a dizer oi, escolher interesses e contar de um lugar, no lugar de três zeros. Prints das jornadas: entra o perfil de quem chegou (49 telas).

### Adicionado — Página pública do projeto (FASE67) (2026-12-26)

- A organização pode abrir uma página do projeto para quem não tem conta: título, objetivo, foto, etapas e o que falta, com "Participar no Arah". Vem desligada e pede confirmação. Participantes, ofertas e local não aparecem, e a página não entra em buscador.
- `GET /p/projects/{id}` (HTML), `PUT`/`DELETE /api/v1/projects/{id}/public-page`. Migração `AddProjectIsPublic`.
- O site publicado precisa ser atualizado com `deploy-web-hosting.py`, que passa a encaminhar `/p/**` para a API.

### Adicionado — Convite, links e busca de lugares (FASE67) (2026-12-26)

- "Convidar vizinhos" durante a fundação e o botão de compartilhar em posts, eventos, projetos e produtos mandam um link que abre o Arah no território e no conteúdo certos. Quem precisa entrar na conta volta para o link depois. Post só de moradores não tem link.
- A busca acha os lugares do mapa por nome ou por tipo ("farmácia", "comer"), com a distância. Sem resultado, dá para pedir aos vizinhos ou ver o mapa.
- Criar ganha "Avisar de um perigo" e "Compra coletiva".
- Produto novo sem foto pede uma, sem impedir a publicação, e produtos com foto aparecem primeiro.
- Os links usam `APP_SITE_URL` (padrão: endereço do piloto). Antes, o link de receber pagamento apontava para um domínio que ainda não existe. Prints das jornadas: entram o convite e a busca (48 telas).

### Corrigido — Alertas iguais em todas as telas (FASE67) (2026-12-26)

- Os avisos oficiais (INMET, INPE) que já apareciam no feed agora aparecem também em Alertas e em Meu Território, para visitantes e moradores. Antes, a tela Alertas dizia "Nenhum alerta ativo" com aviso em vigor.
- Quando uma fonte oficial não respondeu, a tela diz que não conferiu, em vez de dizer que não há alerta (`GET /api/v1/territories/{id}/official-alerts`, com `uncheckedSources`).
- No feed, o aviso oficial fica curto: grau escrito, prazo, fonte e "Ver completo". Em risco alto, Defesa Civil e Bombeiros ficam a um toque, e os membros recebem uma notificação por alerta.
- Um aviso do INMET que não abre (conexão caída ou tempo esgotado) não faz perder os outros da mesma leitura. No app, alerta vencido sai na hora mesmo sem conexão, e Meu Território espera os oficiais antes de dizer que nada pede ajuda.
- Migração `AddSourceAlertSeverity`: coluna opcional com o grau de risco.

### Alterado — Textos que dizem o que acontece (FASE67) (2026-12-26)

- Antes de votar, a tela diz que ninguém vê a escolha no app, que o sistema registra quem votou e que o voto não pode ser trocado. "Governança" passa a ser "Votações".
- "Oferecer algo" começa sem modo marcado: a pessoa escolhe entre vender, emprestar e doar.
- O selo "No ar" sai do diretório (só "Em breve" informa), e palavras como "Configurações" não quebram mais no meio.
- Prints das jornadas: entram o aviso no feed, Alertas e Meu Território com alerta (46 telas).

### Adicionado — Hospedagem: comodidades com filtro, no app (FASE18) (2026-12-26)

- Quem hospeda marca no anúncio o que o lugar tem, e o detalhe mostra. Ao editar, as que já estavam continuam marcadas.
- Em Explorar, além de datas e pessoas, a pessoa escolhe o que o lugar precisa ter (Wi-Fi, aceita animais, entrada sem degraus...). Vale para a lista e o mapa.

### Adicionado — Hospedagem: comodidades com filtro, na API (FASE18) (2026-12-26)

- Quem hospeda informa o que o lugar tem: Wi-Fi, cozinha, aceita animais, estacionamento, máquina de lavar, ar-condicionado e entrada sem degraus (`amenities` ao anunciar e editar). Sem o campo, a edição mantém o que já estava, para um app antigo não apagar nada.
- `GET /api/v1/stays` aceita `amenities` (nomes separados por vírgula) e traz só as hospedagens que têm todas.
- Migração `AddStayAmenities`: uma coluna em `stay_listings`, com nenhuma marcada nos anúncios que já existem. Entra na exportação de dados.

### Corrigido — Hospedagem e BFF: o que a busca e os logs revelavam (FASE18) (2026-12-25)

- A busca por datas recusa entrada que já passou: antes dava para descobrir quando um lugar esteve ocupado no passado.
- O ponto exato e as instruções de chegada só vão para o hóspede se a estadia ainda vale depois de ler a hospedagem.
- Os logs do BFF não guardam mais os valores da consulta (datas, área do mapa, texto procurado), só os nomes e a paginação.

### Adicionado — Hospedagem: buscar por datas e pessoas (FASE18) (2026-12-25)

- Em Explorar, na lista e no mapa, a pessoa escolhe entrada, saída e quantas pessoas e vê só o que está livre em todas as noites, comporta o grupo e aceita aquela quantidade de noites. A reserva já começa com o que ela procurou.
- `GET /api/v1/stays` aceita `checkIn`, `checkOut` e `guests`. Pedido que ainda espera resposta não ocupa as noites.
- O pino do mapa aponta para baixo, no lugar certo; antes a ponta saía para o lado. Prints das jornadas: entra a busca (26 telas).

### Adicionado — Hospedagem no mapa, no app (FASE18) (2026-12-25)

- Em Hospedagem, "Mapa" mostra cada lugar com o preço da noite. Tocar no preço abre o resumo com Reservar; ao mover o mapa aparece "Buscar nesta área", que procura só no pedaço que está na tela.
- Quem hospeda marca o lugar no anúncio, movendo o mapa por baixo do pino, e escolhe o tamanho da região que os outros veem (raio de 200 m a 3 km). O detalhe mostra a região; quem tem a estadia aceita vê o ponto exato na viagem.
- As três abas de Hospedagem cabem inteiras em celular estreito. Prints das jornadas: entram o mapa, a região no detalhe e marcar o lugar (25 telas).

### Adicionado — Hospedagem no mapa: ponto, região aproximada e busca por área, na API (FASE18) (2026-12-25)

- Quem hospeda marca o ponto no mapa e o tamanho da região que os outros veem, de 200 a 3000 m, com 500 de padrão (`PUT` e `DELETE /api/v1/stays/{id}/location`). Os outros recebem só um círculo que contém o ponto; o exato vai para o hóspede com estadia aceita, até a saída.
- `GET /api/v1/stays` aceita `south`, `west`, `north` e `east`: só as hospedagens com o centro da região naquele pedaço do mapa. O ponto exato nunca é consultado e pode estar um pouco fora da área.
- Migração `AddStayLocation`: colunas opcionais em `stay_listings`. O ponto entra na exportação de dados e sai com a conta. O mapa no app vem na próxima entrega.

### Adicionado — Trocas: sugestão do que combina (FASE20) (2026-12-25)

- Quem publicou uma troca vê, no detalhe dela, até 5 trocas abertas dos vizinhos que combinam: primeiro as que servem para os dois lados, depois as que dão o que a pessoa quer e as que querem o que ela dá. Cada uma diz o motivo (`GET /api/v1/demands/{id}/matches`).
- A comparação é pelas palavras do que cada um dá e quer, sem IA. Ficam de fora trocas de quem está bloqueado (dos dois lados), as só para moradores (para visitantes) e as que têm proposta da pessoa, a não ser que ela tenha desistido.
- Prints das jornadas: entra a troca com o que combina (22 telas).

### Adicionado — Hospedagem: bloquear datas no app (FASE18) (2026-12-25)

- Na própria hospedagem, quem hospeda toca em "Bloquear datas", escolhe a primeira e a última noite e pronto; "Liberar" desfaz. A agenda separa o que é estadia do que é bloqueio. Para os vizinhos, são só datas ocupadas.
- Prints das jornadas: entram Hospedagem e a agenda de quem hospeda (21 telas).

### Adicionado — Hospedagem: bloquear datas na agenda, na API (FASE18) (2026-12-25)

- Quem hospeda bloqueia um período (`POST /api/v1/stays/{id}/blocks`, com `from` e `to`, o primeiro dia livre) e libera depois (`DELETE .../blocks/{blockId}`). As noites aparecem ocupadas para todos e não recebem pedido nem reserva automática; que foi bloqueio, só quem hospeda vê (`blocks` no detalhe).
- Noites com estadia aceita não podem ser bloqueadas (409). Pedido que esperava resposta continua na lista, mas só pode ser aceito depois de liberar. Períodos que se cruzam viram um só.
- Migração `AddStayBlocks`: tabela nova `stay_blocks`. Os bloqueios entram na exportação de dados e são apagados com a conta. A tela do app vem na próxima entrega.
- Se a resposta do banco se perde depois de gravar, pedir, aceitar ou bloquear não é refeito: antes, uma reserva automática gravada podia responder "datas ocupadas" por causa dela mesma.

### Corrigido — Fotos: uma troca por vez em cada dono (FASE10 e FASE19) (2026-12-25)

- Duas trocas de fotos ao mesmo tempo no mesmo pedido, oferta, hospedagem, compra coletiva, espaço ou serviço de bem-estar ou projeto podiam somar as duas listas e passar do limite, ou dar erro 500 quando já havia fotos. Agora uma espera a outra, e vale a última lista inteira.
- Uma troca em andamento não grava mais depois que o dono deixa de aceitar trocas (oferta escolhida, pedido ou compra fechados): a permissão é conferida com o dono travado, na transação que grava.

### Adicionado — CI: escolha de ofertas testada num Postgres de verdade (FASE19) (2026-12-24)

- O job `build-test` sobe um `postgres:16` descartável, aplica as migrações e roda `PostgresDemandRepositoryTests`: escolher uma oferta (com e sem contraproposta), pedido já fechado, falha entre as duas gravações, duas escolhas ao mesmo tempo e confirmação perdida. Sem `ARAH_TEST_POSTGRES`, esses testes são pulados.

### Adicionado — Demandas: fotos na oferta (FASE19) (2026-12-24)

- Quem responde a um pedido, a uma oferta ou a uma troca pode mandar até 3 fotos junto. Dá para trocar enquanto a oferta espera resposta. Se as fotos falharem no envio, a oferta fica e a pessoa é avisada.
- Só quem pediu e quem ofereceu veem essas fotos, também ao abrir a mídia pelo id (`demand-offer` em `PUT api/v1/media/owners/{owner}/{id}`).
- Prints das jornadas: entra a tela de oferecer num pedido (19 telas).

### Adicionado — Demandas: contraproposta no app (FASE19) (2026-12-24)

- Quem pediu toca em "Contrapropor" numa oferta em aberto e diz outro valor, outro "quando", ou os dois. Em ofertas ("ofereço") e trocas, só o "quando".
- Quem ofereceu vê a contraproposta na própria oferta e aceita (fica combinado) ou mantém como está.
- Prints das jornadas: entra o pedido com contraproposta (18 telas).

### Adicionado — Demandas: contraproposta dentro da oferta, na API (FASE19) (2026-12-24)

- Quem pediu propõe outro valor ou outro "quando" numa oferta em aberto (`POST /api/v1/demands/{id}/offers/{offerId}/counter`), uma contraproposta por vez. Quem ofereceu aceita (`counter/{counterId}/accept`: vale com os novos termos, o pedido fica combinado e as outras ofertas são recusadas) ou recusa (`counter/{counterId}/decline`: a oferta original continua em aberto). A resposta diz a qual contraproposta se refere: uma tela antiga não aceita termos que a pessoa não leu. Os dois lados são avisados.
- Valor só se negocia em pedidos; em ofertas ("ofereço") e trocas, só o "quando". Quem bloqueou, ou foi bloqueado, não negocia.
- Migração `AddDemandOfferCounter`: três colunas opcionais em `demand_offers`. A tela do app vem na próxima entrega.
- Escolher uma oferta e fechar o pedido passam a ser uma gravação só (também ao escolher sem contraproposta): uma falha no meio não deixa mais a oferta escolhida num pedido aberto.

### Corrigido — Demandas: filtro por prazo sem pedidos vencidos (FASE19) (2026-12-24)

- "Próximos 7 dias" e "Próximos 30 dias" (`neededWithinDays` na API) mostravam também pedidos vencidos há até um dia. Agora só entra o que ainda não venceu.

### Alterado — Merge humano, salvo exceções explicitadas (2026-12-24)

- `AGENTS.md` passa a listar as exceções ao merge humano em `main`, sempre dadas por escrito pelo titular. CI verde e apontamentos tratados continuam obrigatórios; produção e mudanças nas próprias regras de merge ficam fora.

### Alterado — Índice de docs vem no próprio PR (2026-12-24)

- O workflow `Agents Docs Index` deixa de gravar direto na `main` e passa a conferir o índice no PR; se faltar atualizar, falha e diz o comando. O índice perdeu a data de geração e ganhou ordem fixa, para o mesmo conteúdo gerar sempre o mesmo arquivo.

### Corrigido — Gates que davam verde sem verificar (2026-12-24)

- Spec Harness: filtro de teste com aspas escapadas chegava errado ao `dotnet test` e 20 dos 59 comandos rodavam zero testes contando como ok. Agora o filtro chega certo, e comando em que nenhum teste passa falha. Script que sai com erro (inclusive `.sh`) também falha.
- Spec Harness não recompila o mesmo projeto nem repete comando igual; a spec SEC roda só os testes que cita, já que a suíte inteira roda no CI.
- Gate de segredos usa o gitleaks, commit a commit e na resolução de merges; o anterior não via chave AWS, chave privada nem token do GitHub. Sem gitleaks instalado, ou sem a base para comparar, o gate falha em vez de passar. O PR não consegue liberar o próprio segredo: exceções só valem quando já estão na base.
- Auditoria de dependências falha se o `dotnet list` não conseguir rodar.
- GitHub Sync: a etapa final usava sintaxe que não existe no PowerShell e quebrava a execução semanal; o mesmo trecho foi corrigido no Project board sync.
- `scripts/harness/tests/run-harness.tests.ps1` prova que esses casos ficam vermelhos.

### Adicionado — Demandas: prazo no pedido e no filtro (FASE19) (2026-12-23)

- Ao pedir, dá para dizer até quando precisa (opcional; vale até o fim do dia escolhido). Em "Filtrar", o prazo entra ao lado de categoria e valor: qualquer, próximos 7 ou próximos 30 dias. O filtro por raio, também previsto na FASE19, continua pendente.

### Removido — Robôs que comentavam no PR sem verificar (2026-12-24)

- PR Steward e etiqueta `ready-for-merge`: o workflow rodava sem credencial, não lia o PR e marcou como prontos os 199 PRs de 26/10 a 24/12. Sai também a resposta automática a apontamentos, que só conhecia três textos fixos.
- Orquestrador, pareceres de domínio e grafo deixam de comentar em PR (cerca de 12 comentários de texto fixo por PR). O `agents.yml` continua em issues. `next-phase` continua como comando manual.
- `bot-review` e `pr-ready`: falham se o GitHub não responder e não dizem "pronto" com check pendente ou ausente.

### Corrigido — Orquestrador em issues sem regra de coreografia (2026-12-24)

- Com um agente só, os nomes eram colados (`flutterspec-steward`) e a execução quebrava (#706).
- O grafo de agentes gravava chaves em ordem aleatória, e o aviso de "artefato defasado" nunca saía; agora a ordem é fixa e o grafo foi regenerado.

### Adicionado — Demandas: filtrar por categoria e valor no app (FASE19) (2026-12-23)

- Em Demandas, "Filtrar" abre a escolha de categoria e "valor até"; o que foi escolhido aparece no próprio botão e pode ser limpo. Vale para os abertos, junto com Tudo/Demandas/Ofertas. O filtro por prazo fica para quando o formulário pedir a data (a API já aceita).
- Prints das jornadas: entram Demandas e o filtro (17 telas).

### Adicionado — Demandas: filtros por categoria, prazo e valor, na API (FASE19) (2026-12-23)

- `GET /api/v1/demands` (e a jornada `demands` do BFF) aceita `category`, `neededWithinDays` (1 a 365), `minBudgetCents` e `maxBudgetCents`, combináveis com os filtros que já existiam; valor inválido devolve 400. Pedido sem prazo ou sem valor fica de fora quando o filtro correspondente é usado. A tela do app vem na próxima entrega.

### Adicionado — Prints das jornadas principais no CI (2026-12-23)

- O CI publica o artefato `jornadas-<run>`: com a suíte verde, são 15 telas do app em tamanho de celular (login, feed, publicação, Criar, Explorar, Meu Território, perfil, mapa, eventos, mercado, votações, projetos, projeto, notificações e chat), com BFF simulada e dados fictícios.
- Cada print só sai depois de a tela mostrar o esperado e sem estado de erro; se faltar uma jornada, o CI falha, o artefato fica incompleto (ou ausente, se nada chegou a rodar) e o diagnóstico vai em `jornadas-falha-<run>`. Comando local: `npm run test:prints`.

### Design — Prints da FASE66 onda 1 (2026-12-23)

- `design/redesign-territorio-vivo/entregas/fase66-taxa-duas-camadas/` (dados fictícios); frase de abertura da tela "Taxa e divisão" no modelo de duas camadas.

### Adicionado — Taxa do Mercado em duas camadas, onda 1 (FASE66) (2026-12-23)

- Plataforma 4% (global, com vigência e aviso de 60 dias) + território 0–10% (padrão 3%, vai ao fundo). Território sem configuração nunca cobra zero; pedidos novos sem linha de implementador; pedidos antigos mantêm a divisão da época.
- Migração `20261223120000_AddPlatformFeeLayer` converte a taxa antiga de cada território em camada do território.
- API: `market-fees` com as camadas, `market-fees/platform` (GET público, POST administração); `market-fees/split` passa a 403. App mostra e edita só a parte do território.
- ADR-027: a linha da licença comercial passa a refletir a dupla licença vigente (ADR-028).

### Docs — Licenciamento revisado: open source com licença comercial (2026-12-23)

- ADR-028 revisada: o Arah segue open source (AGPL-3.0-only) com licença comercial opcional; a BSL 1.1 (volta a AGPL em 4 anos) fica como plano de contingência, não ativado. Substitui a licença própria fair-code de 2026-12-21.
- Removidos `CONTRIBUTOR_AGREEMENT.md` e `COMMERCIAL_OPERATIONS.md`; `LICENSING_TRANSITION.md`, `IP_AUDIT.md`, `COPYRIGHT.md`, README e spec `commercial-licensing` simplificados.

### Docs — Titularidade afirmada no licenciamento (2026-12-22)

- `IP_AUDIT.md` passa a declarar o titular e o histórico de autoria (todas as contribuições humanas são do titular); IP-01 e IP-02 concluídos. Pendências restantes tratam só de material de terceiros e da ativação (IP-03…IP-09).

### Docs — ADR-029: ciclo territorial sobre o `Project` existente (2026-12-22)

- Registra a reconciliação: um só domínio de projetos, Insights como read model, termos de oferta ao lado do pedido. Fecha o ponto 9 do benchmark.

### Documentação — Licenciamento comunitário/comercial (2026-12-21)

- ADR-028 aceita como direção pelo fundador em 2026-12-22, spec `commercial-licensing`, política futura, minutas, checklist de titularidade/compatibilidade e fluxo CLA. Mantém AGPL-3.0-only e direitos legados; nenhum contrato, tarifa ou cobrança ativada.
- Operação comercial proposta: separar royalties por operador/versão/contrato, serviços institucionais, GMV, fundo e parceiros; incluir novas hipóteses no simulador e conciliar com proposta ADR-027/F66 (#679). Ativação e implementação dependem de gates IP e CI.

### Adicionado — Insights do Território sobre os projetos da main (FASE64) (2026-12-21)

- API `territories/{id}/insights` (visão por dimensão e sugestões com evidência), `insights/dismiss` e `insights/rules` (curadoria liga/desliga regras); BFF fora do cache; migração `20261222100000_AddInsightPreferences` (sugestões dispensadas e regras por território).
- Os projetos vêm do `Project` da main (FASE63) pelo `IProjectRepository`: abertos, concluídos, em formação, necessidades ainda não cobertas pelos compromissos. Sai a regra `pending-project-approval` e a demonstração do ciclo. Substitui o PR #662 (domínio paralelo).
- App: tela "Visão do território" (`/insights`), aberta por Meu Território e pela busca.

### Adicionado — Site público novo no GitHub Pages (2026-12-21)

- `site/`: site institucional estático em quatro páginas (início, para quem vende, prefeituras e instituições, sobre) e 404, com as telas reais do redesign B, aquarelas do design system, fontes locais e metadados para busca e compartilhamento. Texto curto em português simples; 7% para quem vende, com comparação sem citar empresas; nada de projeções, termos de investimento ou detalhes fiscais. Spec `site-institucional`.
- Workflow `site-pages.yml` (envio e deploy em jobs separados): confere links e imagens locais em PR e publica `site/` no Pages a cada push em `main`.
- Descontinuados como site público: DevPortal e wiki (`devportal-pages.yml` removido; `wiki-pages.yml` segue só com build e testes). O conteúdo técnico continua no repositório.
- `.github/FUNDING.yml`: botão "Sponsor" do repositório aponta para o GitHub Sponsors do mantenedor; o "Apoiar" do site também.
### Adicionado — Cooperação: modo e condições das ofertas (FASE65) (2026-12-21)

- Ao oferecer, a pessoa diz como fica disponível — vender, compartilhar, emprestar, doar ou bem comum — e as condições de uso (opcional). Só vender tem preço. Aparece na lista e no detalhe do pedido.
- API: `offerMode` e `conditions` ao criar oferta e na resposta; tabela `demand_offer_terms` (migração `20261222110000_AddDemandOfferTerms`); exportação de dados e exclusão de conta incluem as condições.
- Substitui a parte de cooperação do PR #665 (fechado na reconciliação), sem os arquivos de projetos paralelos.

### Alterado — Meu Território vivo (2026-12-21)

- A aba deixa de ser um catálogo de atalhos por intenção e passa a mostrar o território: o projeto que precisa de ajuda (foto, quem propôs, até duas necessidades com progresso), "Esta semana" (eventos com capa e quem organiza, votações), "Oportunidades" (pedidos e ofertas com a pessoa), "Feito aqui perto" (produtos do mercado) e "Para saber" (alertas). Cada fonte que falha fica de fora; o vazio aparece só quando tudo respondeu sem nada.
- As funções saem da tela: "Procurar no território" (busca) e "Todas as funcionalidades" no fim, além da lupa no topo.

### Alterado — Refinamentos da B, parte 2 (2026-12-21)

- Projeto: quem propôs aparece com avatar e, logo abaixo, quem colabora (até cinco rostos e "N pessoas colaboram"); "O que falta" vem antes das etapas, com "N de M atendidas".
- Mapa: "Projetos" entra na legenda.
- Chat: mensagens de canal e grupo trazem o nome de quem enviou (`senderDisplayName` em `MessageResponse`); o app mostra o nome no começo de cada sequência de outra pessoa (na conversa direta, o nome já é o título).

### Design — Prints da parte 2, Meu Território vivo, Visão do território e Cooperação (2026-12-21)

- `design/redesign-territorio-vivo/entregas/parte-2-territorio-insights-cooperacao/` (dados fictícios, imagens ilustrativas).

### Design — Prints da parte 1 e da busca (2026-12-21)

- `design/redesign-territorio-vivo/entregas/refino-parte-1/` e `entregas/busca/` (dados fictícios, imagens ilustrativas).

### Corrigido — Busca sem repetir pedido (2026-12-21)

- Um pedido que venha nas duas consultas (pedidos/ofertas e trocas) aparece uma vez só na busca.

### Decidido — Modelo econômico em duas camadas (2026-12-21)

- ADR-027 (aceita pelo fundador), spec `F66-modelo-economico` e [FASE66](./backlog-api/FASE66.md): toda receita com camada da plataforma garantida (4%, global) e camada do território (0–10%, padrão 3%, curadoria); total padrão para a loja continua 7%; parceiro local (vários por território, metade da camada do território dos negócios que trouxe, por 12 meses) no lugar do implementador; tabela pública de todas as fontes (vendas, Loja+, assinatura institucional, uso extra, patrocínio, doação, apoio), separada do licenciamento do software proposto no ADR-028.
- Registra três falhas do modelo atual: território sem configuração cobra 0%, curadoria pode zerar a taxa (o piso de 20% é sobre a taxa) e 40% de cada taxa vão para o implementador, que não existe. Somente documentação; o código muda nas ondas da FASE66 após aprovação.
- FASE55 (princípio 5), FASE57 e FASE60 anotadas como afetadas.

### Adicionado — Busca do território (2026-12-21)

- App: tela "Buscar" (`/search`), aberta pela lupa na barra do território (Feed) e no topo de Explorar e Território. Sem texto, mostra o diretório de funções; com texto, acha funções (pelo nome e por palavras próximas, como "carona" → Entregas) e o que está acontecendo no território: projetos, próximos eventos, votações abertas, pedidos, ofertas, trocas e produtos do mercado, com quem criou e o tipo. Sem acento e sem diferença de maiúsculas. O toque abre o próprio item.
- Ícone `search` entra no subconjunto de Material Symbols; o coletor de `tool/gen_material_symbols.py` passa a achar ícones em tuplas de opções (`'nome', ArahTone.`).

### Adicionado — Projetos na LGPD (FASE63) (2026-12-21)

- Exportação de dados: os projetos em que a pessoa aparece (criou, participa, segue ou ofereceu ajuda), com o papel e as ofertas de ajuda dela.
- Exclusão de conta: retira as ofertas de ajuda em aberto, deixa de seguir e sai dos projetos; se era a única organização, a participação mais antiga passa a organizar, e sem mais ninguém o projeto aberto é encerrado. Substitui a parte de LGPD do PR #663 (fechado), agora sobre o `Project` da main.

### Corrigido — Evento por id (2026-12-21)

- O redirecionamento de links mandava `/events/{id}` e `/events/new` para a agenda, então o cartão do feed e "Criar → Evento" caíam na lista. Agora abrem o evento e o formulário (links de e-mail para um evento também).

### Alterado — Refinamentos da B, parte 1 (2026-12-21)

- Criar: cada intenção abre o formulário dela — Oferecer e Pedir abrem a folha de pedido/oferta já no modo certo, Troca abre a folha de troca, Evento abre `/events/new`, Vender abre o cadastro de produto; publicado, o pedido abre direto.
- Cartões do feed e "Precisa de você": evento abre o próprio evento (`/events/:id`) e votação abre a própria votação (`/governance/votings/:id`, com atalho "Ver todas as votações"), sem passar pela lista.
- Cartões do feed mostram quem está por trás (avatar e "Fulano organiza / pede / oferece / propõe troca", "Proposto por").
- Contraste: `fg3` (texto sutil) passa de #6B7164 para #7E8577 (4,55:1 sobre `card`, AA).

### Design — Refinamentos da B após benchmark (2026-12-21)

- Quadros comparativos (main × proposta) e plano em `design/redesign-territorio-vivo/entregas/refinamentos-benchmark/`: Meu Território vivo, diretório pesquisável, Criar direto no formulário, cartões com autor e destino na entidade, projeto com "O que falta" no topo, contraste de `fg3` e reconciliação dos PRs paralelos (#659–#665). Só proposta; app sem mudança.
- Prints da onda 4 (foto no chat, projeto com lugar, filtro e pino de Projetos no mapa) em `design/redesign-territorio-vivo/entregas/onda-4-chat-mapa/`.

### Adicionado — Projetos no mapa (FASE63) (2026-12-21)

- API: local opcional do projeto (latitude, longitude e nome) ao propor ou por `PUT/DELETE api/v1/projects/{id}/location` (organização); migração `20261221180000_AddProjectLocation`.
- `map/pins`: tipo `project` para projetos abertos com local, só para quem é do território.
- App: "Onde acontece" ao propor e no detalhe (escolha entre os lugares do mapa); filtro "Projetos" no mapa e toque que abre o projeto.

### Adicionado — Foto no chat (2026-12-21)

- App: botão de anexar foto na conversa (galeria ou câmera), prévia antes de enviar com opção de tirar, foto no balão com visualizador em tela cheia.
- API: mensagem só com foto passa a valer (tipo `Media`, sem texto); sem foto, o texto continua obrigatório. Na caixa de entrada, a prévia de uma mensagem só com foto é "📷" (só com áudio, "🎤").

### Adicionado — Cartões contextuais no feed (2026-12-20)

- App: o feed intercala cartões de eventos próximos, votações abertas, compras coletivas e pedidos/ofertas/trocas do território (depois do 2º post e a cada 3 posts), cada um com o tipo, um bloco de domínio (data, progresso) e a ação com verbo próprio (Participar, Votar, Entrar na compra, Posso ajudar, Tenho interesse, Propor troca). Com filtro ativo, só publicações. Feed vazio mostra o que já acontece no território (ADR-026).

### Alterado — Navegação território vivo, onda 1 (2026-12-20)

- App: bottom-nav Feed · Explorar · Criar · Território · Perfil (ADR-026). O botão central abre a folha "O que você quer fazer?" (compartilhar, oferecer, pedir, evento, proposta, troca, vender), cada opção levando à jornada existente.
- App: aba "Meu Território" no lugar do hub de Serviços — o que precisa de você (eventos próximos e votações abertas), intenções (cooperar, trocar e comprar, cuidar, participar) e o diretório completo em `/services`.
- UI kit e smoke do e2e acompanham os novos rótulos.

### Adicionado — Proposta de redesign “território vivo” (2026-12-20)

- `design/redesign-territorio-vivo/`: protótipo navegável comparando o app atual (19 capturas reais da build web) com três direções de redesign (A conservadora, B equilibrada, C transformadora), 15 telas, três estados de território em Socorro, fluxo demonstrativo do Rio do Peixe, avaliação heurística e estratégia incremental. Somente design; nenhum código do app foi alterado. Aguarda aprovação da direção visual.

### Documentação — Prints de fotos e carrossel (2026-12-21)

- `design/redesign-territorio-vivo/entregas/onda-3-fotos/`: telas com fotos (feed, projetos, eventos, mercado, produto) da build `main-c66ff98`, com dados e ilustrações fictícios.

### Adicionado — Fotos em eventos, produtos e cartões do feed; Projeto no feed (2026-12-21)

- Eventos: anexar fotos ao criar (a primeira é a capa; a API já aceitava `coverMediaId`/`additionalMediaIds`), capa no cartão da lista e carrossel no detalhe.
- Mercado: a busca (`marketplace/search`) passa a trazer as fotos dos produtos — antes vinha sempre sem imagem; a página do produto mostra carrossel quando há mais de uma foto.
- Feed: cartões contextuais mostram a capa (evento, compra coletiva, pedido/oferta/troca, projeto); novo cartão **Projeto** com "Ver o que falta" para projetos com necessidades em aberto.
- `MediaPickerField(allowVideo: false, maxItems: …)` para quem guarda só fotos e tem limite próprio (eventos: até 6); o texto do campo mostra o limite e a escolha da galeria para nele.
- Smoke Playwright `projects.smoke.spec.js`: Território → projeto → oferecer ajuda.

### Adicionado — Fotos nos projetos (FASE63) (2026-12-21)

- API: projeto é dono de mídia (`media/owners/project/{id}`), até 10 itens e 1 vídeo; só a organização troca, com o projeto em formação ou em andamento. Lista e detalhe trazem `media`.
- App: fotos ao propor, capa no cartão da lista, carrossel no detalhe e "Pôr fotos"/"Editar fotos" para a organização.

### Adicionado — Projetos do território no app (FASE63, onda 2) (2026-12-21)

- App: `/projects` com Perto e Participo; morador propõe (nome, objetivo, área e etapas — a primeira é a de agora), visitante vê o aviso. Criar → Projeto abre o formulário.
- Detalhe: situação, quantas pessoas faltam para começar, etapas com progresso, o que falta em cada necessidade, participar, sair, seguir, oferecer ajuda (quantidade e recado, visível só para a organização) e desistir.
- Organização: acrescenta necessidades, confirma a ajuda oferecida e marca como cumprida.
- Meu Território: "Projetos" em Participar e projeto com necessidades em aberto em "Precisa de você".

### Adicionado — Projetos do território, backend (FASE63, onda 1) (2026-12-20)

- API `api/v1/projects`: morador propõe (nasce em formação e fica ativo com 3 participantes), participa e sai (o último organizador não sai); todos os membros seguem e oferecem ajuda às necessidades; a organização edita, troca etapas, cuida das necessidades e confirma ou marca compromissos como cumpridos; quem ofereceu desiste. Compromissos visíveis só para quem ofereceu e a organização; um compromisso em aberto por pessoa e necessidade.
- Avisos de ativação e de compromissos pelo outbox; histórico das mudanças no detalhe.
- InMemory e Postgres (SQL, migração `20261221120000_AddTerritoryProjects`); jornada BFF `projects`.

### Adicionado — Spec FASE63 Projetos do território (2026-12-20)

- `docs/specs/features/F63-projetos-territorio.spec.yaml` e `docs/backlog-api/FASE63.md`: modelo de domínio, API, BFF, app, 19 critérios de aceite e as decisões D1–D5 confirmadas. Onda 3 da alternativa B (ADR-026).

### Corrigido — Mercado da demonstração aparece na hora (2026-12-19)

- Criar os dados de demonstração limpa o cache das funções do território: o Mercado ligado aparece na hora, sem esperar 5 minutos.
- **Mapa sem pontos com contas sem e-mail**: o contexto compartilhado tratava o e-mail do usuário como obrigatório; ler uma conta sem e-mail (as de demonstração, ou quem entrou sem e-mail) quebrava a lista de pontos do mapa e o seletor de lugar da loja. Agora o e-mail é opcional ali também, como no banco e no domínio.

### Corrigido — Repasse só depois da venda confirmada; taxa cobrada uma vez (2026-12-19)

- **Taxa cobrada duas vezes**: o total do pedido somava a taxa ao preço e o repasse também a descontava de quem vende. Agora quem compra paga o preço anunciado e a taxa sai só da parte da loja.
- **Venda pendente ficava presa**: com prazo de retenção no território, a venda paga nunca saía de "aguardando liberação". Agora ela fica confirmada quando passa o prazo para reclamar sem estorno, ou na hora em que quem comprou toca **"Recebi o pedido"**, e entra no próximo repasse.
- **Minhas compras** (Perfil): compras pagas com a loja, o valor e o botão "Recebi o pedido". API `POST api/v1/transactions/{id}/confirm-received` (só quem comprou) e `GET api/v1/users/me/purchases` com `storeName` e `awaitingReceipt`.

### Adicionado — Entrada de loja em quatro passos e "esta loja é minha" (2026-12-19)

- **Abrir minha loja** virou uma jornada: por onde começar (do zero ou a partir de um lugar do mapa), dados e contatos da loja (WhatsApp, telefone, Instagram), como receber (combinar pelo chat ou pelo app, sem mensalidade) e revisão. No fim: loja no ar, "Cadastrar primeiro produto" e, para quem escolheu receber pelo app, "Configurar recebimento".
- **Lugar do mapa → loja**: escolhendo um lugar importado das fontes abertas, nome, telefone e descrição vêm preenchidos e o pedido vai para a curadoria. Na folha do lugar no mapa, "É o seu comércio?" pede o lugar (ou leva a abrir a loja); confirmado, mostra "Loja na Arah". Em Minha loja, a linha "Lugar no mapa" mostra o pedido.
- **Curadoria**: tela "Lojas no mapa" (Perfil) para confirmar ou recusar. Um lugar tem no máximo uma loja confirmada.
- **API**: `api/v1/territories/{id}/place-claims` (POST pedir; GET curadoria; GET `me`; POST `{claimId}/approve|reject`; GET `places/{mapEntityId}`), tabela `place_claims` (migração `20261219200000_AddPlaceClaims`, SQL puro). BFF `territories/{id}/place-claims...`, fora do cache.

### Adicionado — Taxa e divisão configuráveis por território (2026-12-19)

- **Tela "Taxa e divisão"** (Perfil, curadoria): a curadoria eleita ou a administração muda a taxa de produtos e serviços (0 a 50%) e a divisão entre implementador local, fundo do território e plataforma. Quem não pode mudar vê só a leitura.
- **Nunca retroage**: a divisão nova vale a partir de agora; a anterior fica guardada com a data em que deixou de valer e continua valendo para pedidos já pagos (estorno e consolidado usam a da época). Antes, uma regra substituída deixava de valer até para o passado.
- **Piso da plataforma**: a curadoria não põe a parte da plataforma abaixo de `FeeSplit:MinPlatformSharePercent` (padrão 20%); a administração não tem piso.
- **API**: `PUT api/v1/territories/{id}/market-fees/split` e `.../market-fees/rates`; `GET .../market-fees` traz `minPlatformPercent` e `canEdit`. `PUT api/v1/platform-fees` recusa percentual acima de 50% ou valor negativo.

### Alterado — Vender sem assinatura, taxa só sobre a venda (2026-12-19)

- **Receber pelo app não exige mais plano pago**: a loja liga "receber pelo app" só com o cadastro fiscal em dia (quando o território exige). A Arah fica com uma taxa sobre a venda confirmada, descontada no repasse; venda combinada pelo chat e paga por fora continua sem taxa. O gate comercial (`MarketplaceAdvanced`) saiu.
- **Taxa pública**: `GET api/v1/territories/{id}/market-fees` (sem login; BFF `territories/{id}/market-fees`, fora do cache) mostra a taxa por tipo de item e a divisão entre implementador, fundo do território e plataforma.
- **No app**: "Abra sua loja" mostra "Sem mensalidade"; em Minha loja, a linha "Taxa do Mercado" diz quanto é e, tocando, como a taxa se divide; cada venda mostra a taxa descontada.

### Adicionado — Dados de demonstração do Mercado (2026-12-19)

- **"Criar dados de demonstração"** (Mercado desligado, só a administração): liga o Mercado no território, define taxa de 8% e prazo de reclamação de 7 dias (onde ainda não havia), e cria quatro lojas, onze itens, uma feira e uma votação fictícios, todos com "(demonstração)" no nome; as donas são contas de demonstração sem login (provedor `demo`). Rodar de novo não duplica.
- **API**: `GET/POST api/v1/territories/{id}/market-demo` (BFF `territories/{id}/market-demo`, fora do cache).

### Corrigido — Sessão no navegador, alerta vencido e Métricas (2026-12-19)

- **Sessão não cai mais com várias abas**: o refresh token é de uso único e fica no armazenamento do navegador; quando outra aba da mesma conta renova primeiro, esta espera e passa a usar a sessão nova em vez de sair e revogar a renovação da outra. Sair da conta de propósito continua encerrando a sessão em todas as abas. Falha passageira ao renovar (sem rede, servidor acordando, 5xx) não tira a pessoa da conta nem ao abrir o app.
- **Alerta oficial vencido sai do feed ao abrir o feed**: não depende mais de a sincronização agendada rodar (no piloto o servidor dorme entre acessos e o aviso do INMET "válido até 11/12" seguia no feed). Conferência no máximo a cada 5 minutos por território, também antes de calcular as Métricas; escondidos e recusados ficam fora antes de paginar o feed.
- **Métricas contam só posts no ar**: alertas vencidos e posts escondidos ou removidos não entram mais no total.

### Adicionado — Salvos do Mercado (2026-12-19)

- **Marcador do produto preenchido quando salvo** (antes ficava só o contorno) e comparação de território sem diferenciar maiúsculas.
- **Salvar produto do Mercado**: marcador na página do produto; a aba Mercado de Salvos (antes sempre vazia) lista os itens com loja, preço e "Indisponível agora" quando esgotou ou a loja pausou. Item ou loja arquivados saem da lista.
- **API**: `GET/PUT/DELETE api/v1/users/me/saved-items[/{itemId}]` (BFF `me/saved-items`, fora do cache); tabela `saved_store_items` (migração `20261219120000_AddSavedStoreItems`, SQL puro).

### Corrigido — Pente fino: telas de erro, vazio e entrada (2026-12-19)

- **Mensagens sem detalhe técnico**: sem conexão o app não fala mais de "BFF" nem de `localhost`; resposta ilegível não mostra "HTTP 200"; 403 sem texto da API diz "Você não tem permissão" (antes falava de localização para qualquer recusa); texto de exceção nunca chega à tela.
- **Erro que parecia vazio**: a conversa mostra erro com "Tentar de novo" em vez de "Diga olá"; enviar Aratá não mostra "Disponível 0" nem "passa do saldo" sem o saldo carregado; receber mostra "—" no saldo e o nome vem do perfil; créditos mostram erro em vez de "Nenhum crédito ainda"; a Gestão diz que não conseguiu conferir os pedidos para morar em vez de "Nenhum pedido esperando".
- **Ícones de erro**: cadeado só quando é falta de permissão (Governança, Alertas); o aviso de erro fica sempre com o mesmo tom.
- **Telas que faltavam**: Fontes de dados sem fonte ganha estado vazio; Recursos do território e Dar crédito ganham "Tentar de novo"; Lugares para validar vazio mostra "Atualizar"; sacola vazia leva ao Mercado.
- **Fundar o território**: quando alguém já fundou, a tela diz isso e leva a confirmar residência (antes dizia "ninguém mora aqui" e "alguém já fundou" juntos); "1 morador" e "1 dia" no singular.
- **Termos e privacidade antes da conta**: abrem sem login e aparecem no cadastro.
- **Login com Google no navegador**: janela bloqueada pelo navegador agora explica o que fazer.
- **Situações em português** (Assinatura, Loja): "Ativa", "Cancelada"… em vez de `ACTIVE`.
- **Computador**: em tela larga o app fica numa coluna centralizada, sem esticar botões de ponta a ponta.
- **No piloto**: Carteira sem saldo deixa "Enviar" desligado; Alertas e Eventos vazios explicam o que aparece ali e como começar; o botão de reportar alerta tem nome.

### Corrigido — Integridade das conexões e do bloqueio (2026-12-19)

- **Bloquear encerra a conexão**: bloquear alguém desfaz a conexão e derruba os pedidos pendentes nos dois sentidos. Antes a conexão continuava de pé e um pedido podia ser aceito depois do bloqueio. Pedir e aceitar conexão passam a checar bloqueio nos dois sentidos.
- **Contas bloqueadas em qualquer aparelho**: `GET api/v1/blocks/users` lista quem a pessoa bloqueou, com nome e data; o app sincroniza a lista (antes ela ficava só no celular onde o bloqueio foi feito).
- **Pedido recusado ou conexão desfeita não trava mais o par**: dá para pedir de novo (o registro antigo é reaberto). A lista não mostra recusados nem desfeitos, e quem pediu não fica sabendo que foi recusado.
- **Cancelar pedido enviado**: `DELETE api/v1/connections/{id}` cancela o pedido ainda sem resposta (só quem pediu); continua desfazendo conexão aceita.
- **Pedidos cruzados**: pedir a quem já te pediu avisa para aceitar; aceitar encerra um pedido duplicado no sentido contrário.
- **"Só amigos de amigos"**: a opção de quem pode me adicionar exigia algo que nunca acontecia (ninguém conseguia pedir). Agora vale para quem tem ao menos uma conexão em comum.
- **Busca e sugestões sem varrer a plataforma**: só alcançam pessoas dos territórios de quem busca, nunca quem está bloqueado (nos dois sentidos); a busca de diretório exige ser do território. Sugestões vêm com quem tem mais amigos em comum primeiro.
- **Privacidade que vale**: "Mostrar conexões no perfil" e "Quem pode ver minhas conexões" passam a decidir se o número de conexões aparece no perfil público (`connections` em `profile/stats`).
- **Tela de Conexões**: nome e inicial de cada pessoa, seções "Pedidos recebidos", "Suas conexões" e "Pedidos enviados", aceitar/recusar, cancelar pedido e desfazer conexão com confirmação, toque abre o perfil. A API devolve `otherUserId` e `otherDisplayName`. Sem status cru em inglês e sem pedido enviado aparecendo como "Conexão ativa".

### Melhorado — Telas da Inteligência Territorial (2026-12-19)

- **Alerta no feed**: o post do alerta verificado ganha um painel com gravidade, até quando vale ("vale até hoje 20:27"), a fonte e "Ver alerta"; o texto fica só com o resumo.
- **Fila da curadoria**: o sinal mostra "vale até hoje 20:27 · há 20 min", a nota num selo e as parcelas só quando pedidas ("Como a nota foi calculada").
- **Alerta no mapa**: o detalhe mostra a área do alerta num mapa pequeno e "Ver no mapa" abre o mapa centralizado nela (`/map?lat=&lon=`). A API devolve a área (`area`) no alerta.
- **Encerrar separado de atualizar**: atualizar é só o texto; encerrar é um botão próprio, com confirmação.
- **Política para quem não é da curadoria**: em frases ("Entram: Clima, Desastres…"), sem interruptores parados.
- **Salvar política** só aparece quando há mudança, preso embaixo, com Descartar.
- **Operação em português** (Saudável, Instável, Fora do ar) e o aviso de formato mudado em destaque.
- Datas relativas ("há 20 min", "hoje 19:29", "ontem 18:00") na linha do tempo, no histórico e na fila.

### Corrigido — Rótulos cortados nas listas de ajustes e validade do sinal (2026-12-19)

- Linhas de ajuste com detalhe e interruptor (Recursos do território, Política da inteligência, Operação) quebravam o rótulo no meio da palavra ("Inteligên/cia"). Agora o rótulo fica em cima e o detalhe embaixo, em até duas linhas.
- Na decisão de um sinal, a escolha da validade cortava "Manter"; virou fichas que quebram linha.

### Corrigido — Login com Google no app web (2026-12-18)

- No navegador, "Entrar com Google" quebrava com "Null check operator used on a null value": o build web não trazia a configuração do Firebase. Agora o app web lê a configuração do próprio Firebase Hosting (`/__/firebase/init.json`, servido quando o projeto tem um app web registrado) e entra com o popup do Firebase (sem client ID no build). Sem Firebase configurado, a tela diz que o login com Google está indisponível em vez de quebrar.
- Pré-requisito no projeto: um app web registrado no Firebase (`infrastructure/gcp-free/README.md`).

### Adicionado — Inteligência Territorial: política do território, contrato do provedor e demonstração (2026-12-18)

- **Política por território (TI-202)**: cada território escolhe as categorias que entram (clima, desastres, infraestrutura, deslocamento, saúde, notícias, outros), a nota mínima para ir à fila, o prazo da curadoria, a partir de que gravidade as pessoas são avisadas e quais categorias publicam sem revisão. Categorias sensíveis nunca publicam sozinhas. Sem política gravada vale o modelo do piloto. Todo mundo vê; a curadoria muda; cada mudança fica no histórico com o antes e o depois. Tela "Política da inteligência" no app (Funções do território → Inteligência).
- **Contrato do provedor (TI-701)**: o CI confere as respostas gravadas do World Monitor e o pin de versão. Em produção, resposta fora do formato vira aviso de quebra de contrato no painel da administração (com log e auditoria).
- **Operação no app**: a administração vê a saúde, a cota e a última busca de cada provedor, liga o desligamento de emergência e gera sinais de demonstração (fictícios, com a fonte dizendo isso) para testar o fluxo inteiro no território.
- **Alertas verificados** na tela de Alertas, para todo mundo.
- Migração `AddTerritoryIntelligencePolicy`. Specs TI-202 e TI-701.
- O prazo padrão da curadoria passa de 6 h para 1 h (modelo do piloto).

### Adicionado — Inteligência Territorial, TI-2 e TI-3 (2026-12-18)

- **Fila da curadoria (TI-2)**: cada sinal externo novo é correlacionado com os territórios que têm a flag `INTELLIGENCEENABLED` ligada (Funções do território). A nota é determinística e vem em parcelas: gravidade, confiança da fonte e área no território. Com nota ≥ 40 e ainda válido, o sinal abre um item `SignalReview` na Moderação. A curadoria aprova, ajusta (título, resumo, gravidade, validade) ou recusa; ajustar e recusar exigem justificativa; vencido não aprova; a segunda decisão recebe 409. A varredura tira da fila o que venceu e marca o que passou do prazo. Tudo auditado com o retrato da política.
- **Alerta publicado (TI-3)**: aprovar publica um post de alerta no feed, com ponto no mapa, bloco de fonte obrigatório e validade. A notificação `intelligence.alert` respeita a preferência "alertas". A linha do tempo só acrescenta registros; a curadoria publica atualizações e encerra; vencido sai do feed e do mapa. Jornada BFF `intelligence` e tela do alerta no app (aberta pelo post). Publicação automática por categoria (`Intelligence:AutoPublishCategories`) existe, mas vem vazia.
- Migração `AddSignalTerritoryMatches` (`signal_territory_matches`, `alert_updates`). Specs TI-201 e TI-301.

### Adicionado — Inteligência Territorial, TI-1 (1ª entrega) (2026-12-17)

- Base para receber sinais externos (alertas de clima, desastres) sem publicar nada: porta agnóstica de provedor (ADR-023), normalização com hash estável, deduplicação, cota diária por provedor reservada antes de buscar (conferir e somar numa operação só, mesmo com várias instâncias), alarme em 80% e bloqueio antes do teto, desligamento de emergência gravado e auditado (com o Postgres vale para todas as instâncias) e saúde dos provedores. Item malformado da resposta não derruba o lote: conta como rejeitado. O World Monitor é o 1º provedor: por padrão lê as respostas gravadas da TI-0 (zero chamada real no CI); REST só com `Mode=rest`, URL e chave em segredo. Postgres: migração `AddIntelligenceFoundation`. Admin: `GET /api/v1/admin/intelligence` e `POST /api/v1/admin/intelligence/emergency-off` (SystemAdmin). Tudo desligado por padrão (`Intelligence__Enabled`). Specs TI-101, TI-102 e TI-103.

### Alterado — território fundado já nasce com o básico ligado (2026-12-17)

- Ao fundar um território, a API liga avisos, eventos, mercado, fotos nas publicações e conexões entre moradores, para quem chega não encontrar telas de "desligado" (Socorro nasceu com o Mercado desligado). Soma ao que já estivesse ligado e grava junto com a fundação. A lista é configurável (`TerritoryFounding__DefaultFeatures__0=MarketplaceEnabled`, ...); sem valor vale a padrão. Chat e acesso remoto continuam a critério da curadoria em Funções do território. Territórios já fundados não mudam (F14, AC-F14F-8).

### Corrigido — fotos da galeria no app web e Mercado desligado (2026-12-17)

- **Fotos no app web**: a CSP do site (auditoria de 08/12) não liberava `blob:` em `connect-src`, que é como o navegador entrega o arquivo escolhido na galeria; a leitura era bloqueada e o app avisava "foto(s) não abriram (formato não suportado)" para fotos PNG/JPEG comuns. `connect-src` passa a liberar `blob:` e `data:`; o teste de fumaça confere (F15, AC-F15-9).
- **Mercado desligado**: em território com o Mercado desligado o carrinho responde 404 e a tela mostrava a mensagem técnica do cliente HTTP, em inglês. Agora a tela explica que o Mercado ainda não está ativo no território e leva às funções do território, onde a curadoria liga. "Minha loja" trata o 404 como "sem loja". Qualquer 4xx sem texto da API vira mensagem curta em português em vez do texto do Dio (F55, AC-F55A-5).

### Segurança — System.Text.Json corrigido no Arah.Api (2026-12-16)

- O `Serilog.AspNetCore` 10 trazia o `System.Text.Json` 10.0.0, com dois alertas altos (GHSA-jhxf-6qff-p2jg e GHSA-mr7c-36pq-2g89). O `Arah.Api` passa a fixar a 10.0.16; `dotnet list package --vulnerable` volta a ficar limpo. O lockfile do `Arah.Infrastructure` foi regenerado e voltou a bater com o projeto (SkiaSharp no lugar do ImageSharp).

### Corrigido — post sem título não repete a legenda (2026-12-16)

- Quando a pessoa não escreve título, o app ainda manda à API a primeira linha da legenda como título, mas o card no feed e na tela do post passa a mostrar só a legenda, como no Instagram. Antes, a mesma frase aparecia duas vezes (em negrito e no texto). Título escrito pela pessoa continua aparecendo (F15-publicacao-carrossel, AC-F15-8).

### Alterado — licença AGPL-3.0, direitos autorais e política de marca (2026-12-09)

- A licença passa a ser a GNU AGPL-3.0 (`AGPL-3.0-only`), no lugar do par contraditório MIT (`LICENSE`) e "Licença Comunitária e Territorial" (`LICENSE.pt-BR`). Quem oferecer uma versão modificada do Arah como serviço pela rede precisa oferecer o código-fonte correspondente aos usuários dessa versão (seção 13).
- Titular identificado: Raphael de Souza Oliveira Silva (`docs/legal/COPYRIGHT.md`), com opção de licença comercial.
- `LICENSE.pt-BR` vira um resumo em português sem valor legal; `docs/legal/TRADEMARKS.md` define o uso do nome e do logotipo Arah; `CONTRIBUTING.md` ganha a seção "Licença das contribuições".
- Metadados de licença da API (Swagger e `openapi.json` do devportal) e `docs/STRUCTURE.md` passam de MIT para AGPL-3.0-only.

### Corrigido — mapa abre no território e folha do pin diz o tipo do lugar (2026-12-08)

- Abrindo o mapa direto (link ou recarregar a página), ele ficava no Brasil inteiro e sem o contorno: o território e os pontos chegavam depois do mapa. Agora a câmera vai para o território quando os dados chegam (se a pessoa ainda não mexeu no mapa), e o detalhe do território tenta de novo uma vez se falhar.
- A folha do pin dizia "Estabelecimento / ponto no mapa" até para cachoeira e morro. Agora mostra o tipo (Cachoeira, Pico / morro, Hospedagem, Comer e beber...) e "a confirmar" enquanto o lugar é sugestão.

### Adicionado — mapa com cores por tipo e detalhes do lugar ao tocar no pin (2026-12-08)

- Cada grupo do filtro do mapa tem uma cor própria (natureza verde, água ciano, comer amarelo, hospedagem roxo, compras azul, saúde vermelho, serviços cinza, passeios rosa), como no Google Maps: o pin é preenchido com a cor e o ícone fica escuro; o ícone do chip usa a mesma cor. Tokens `mapNature`…`mapTours` em `design-system/tokens/app.tokens.json`.
- Ao tocar num lugar importado, a folha mostra o que as fontes abertas têm: foto pública (Wikimedia Commons, pelo Wikidata, pela tag do OSM ou, em pontos de referência como cachoeira, mirante, igreja e praça, por uma foto tirada a até 200 m cujo nome cita o lugar) com autor e licença no crédito, descrição, endereço, telefone, site/Instagram e horário. Tocar numa linha copia o texto.
- `GET /api/v1/map/entities/{id}/details` (jornada BFF `map`), tabela `map_place_details`. Os lugares já importados ganham os detalhes na próxima execução do OpenStreetMap, que a migração antecipa.
- O teste ao vivo de Socorro passa a contar quantos lugares têm foto, endereço, telefone, site e horário.

### Corrigido — publicar com várias fotos pelo navegador (2026-12-08)

- No site, escolher mais de uma foto mostrava "Confira as permissões do app" e não montava o carrossel. O seletor do navegador não aplica o limite de fotos: agora a escolha é livre e o post fica com as primeiras 10, avisando das que sobraram.
- Uma foto que o aparelho não consegue abrir (ex.: HEIC no navegador do computador) fica de fora sem derrubar as outras, com aviso próprio em vez da mensagem de permissão. O erro real vai para o console.
- Teste de ponta a ponta no navegador (`composer-photos.smoke.spec.js`): escolhe 3 fotos reais (JPEG e PNG) e confere o carrossel "1/3".

### Corrigido — versão web continuava antiga depois de publicar (2026-12-08)

- O Flutter não põe hash no nome do `main.dart.js` nem do `flutter_bootstrap.js`, e o Firebase Hosting os servia com cache de 1 h: depois de uma publicação, o navegador seguia rodando a versão anterior (no piloto, o mapa de Socorro aparecia com um ícone só). Agora esses arquivos e os manifestos são revalidados a cada abertura (`no-cache`, com ETag).

### Adicionado — território que já nasce com mapa: fontes de dados abertos por território (2026-12-08)

- Cada fonte de dados abertos vira uma funcionalidade do território: nasce ligada, com frequência própria (padrão, mínimo e máximo). Catálogo com 14 fontes (OpenStreetMap, Overture, Foursquare, Cadastur, IBGE CNEFE, CNUC, CNPJ, MapBiomas, GBIF, Wikidata, INMET, INPE Queimadas, Defesa Civil, Open-Meteo).
- Primeiro conector: OpenStreetMap pela Overpass API. Lugares com nome dentro do território (cachoeiras, praias, mirantes, comércios, pousadas, escolas, órgãos públicos) entram no mapa como sugestão pública; moradores confirmam e a curadoria valida ou rejeita. Lugar já existente (até 50 m e nome parecido) não duplica; rejeitado não volta.
- A curadoria liga/desliga, ajusta a frequência e pede "atualizar agora" (`GET/PATCH/POST api/v1/territories/{id}/data-sources`). Fonte desligada esconde as próprias sugestões (validadas ficam). Alertas oficiais de risco só a administração desliga. As demais fontes aparecem como "em breve".
- Agendador único (`DataSourceSyncWorker`, a cada 15 min; também no `POST internal/jobs/run`): roda poucas fontes vencidas por passada, com espera dobrada em caso de falha. Configuração na seção `DataSources`.
- Alertas oficiais para todos: avisos do INMET (RSS + CAP, só o aviso cujo polígono toca o território) e focos de calor do INPE (CSV diário, últimas 24 h, dentro do território ou a até 5 km) viram post de alerta público no feed, com pin no mapa e autor "Arah · dados abertos". Sem curadoria e sem depender do recurso de posts de alerta. Focos de uma execução viram um post só; vencido, o alerta sai do feed e do mapa; desligar a fonte esconde os em vigor.
- Mapa com ícone por tipo de lugar e filtros em chips no topo, estilo Google Maps (Natureza, Comer, Hospedagem, Compras, Saúde, Serviços, Passeios, Alertas, Eventos, Corpos d'água). O tipo (`kind`: cachoeira, praia, mirante, comida, hospedagem, camping, comércio, saúde, escola, igreja...) vem do OpenStreetMap e vai até o pin (`map/pins`, `map/entities`); o filtro roda no aparelho, sem nova consulta. Coluna `map_entities.Kind`.
- Teste de ponta a ponta ao vivo em Socorro (workflow `data-sources-live`, roda no PR quando o código das fontes ou do mapa muda; fora do CI normal): o backend consulta IBGE, OpenStreetMap, INPE e INMET de verdade, e o app web abre o mapa com esses pins e os tiles reais, conferindo cada filtro e guardando um print por filtro (artefato `socorro-mapa`). Servidores Overpass com reserva (`DataSources:OverpassEndpoints`); aviso repetido do INMET vira um post só.
- App: Gestão → **Fontes de dados**. Tabelas `territory_data_sources`, `seeded_map_entity_links` e `territory_source_alerts`, coluna `map_entities.Kind` (migração `AddTerritoryDataSources`).
- Spec `F14-semeadura-dados-abertos`; testes `TerritoryDataSourceServiceTests`, `OverpassPlacesConnectorTests`, `AlertsConnectorsTests` e `territory_data_sources_test.dart`.

### Adicionado — publicar como no Instagram: carrossel de até 10 fotos (2026-12-08)

- Tela Publicar com a mídia primeiro: até 10 fotos de uma vez (galeria) ou pela câmera, prévia em carrossel no formato do post (1:1, 4:5 ou 1,91:1; a capa decide até a pessoa trocar), fila para reordenar arrastando e tirar fotos, capa marcada.
- Cada foto sobe já recortada no formato escolhido (até 1080 px de largura) e por bytes: no navegador o envio falhava porque usava o caminho do arquivo.
- Legenda no lugar do título; o título ficou opcional (sem ele, vai a primeira linha da legenda).
- Feed: o post mostra todas as fotos num carrossel no formato da primeira, com contador 1/N e bolinhas; dois toques na foto curtem. Antes só a primeira foto aparecia, numa faixa de 168 px.
- Kit de design (handoff): foto do post em 4:5, sem véu, como no feed.
- Spec `F15-publicacao-carrossel`; testes `post_draft_test.dart`, `post_carousel_test.dart` e `create_post_screen_test.dart`.

### Segurança — curadoria só no próprio território e curadoria provisória limitada (2026-12-08)

Correções da auditoria de 08/12 (spec `SEC-auditoria-2026-12`), parte 1:

- **A1/A2**: pedido de residência e caso de moderação de outro território passam a ser 404 (antes a curadoria de qualquer território decidia com o id).
- **A3**: a curadoria provisória da fundação (dada só pela localização informada pelo app) não decide residência, moderação, créditos, taxas, equipe financeira nem pedidos abertos de morador até a eleição. Recursos, validação de lugares e alertas e convites seguem liberados. A tela de Gestão explica isso.
- **M3**: sugerir território exige login e no máximo 500 pontos de contorno.
- **M4**: no máximo 3 bairros novos por pessoa em 24 h (acima disso entra no município); consultas ao Nominatim com cache por ponto e um pedido por segundo.
- **B1/B2**: métricas de cache e configuração de armazenamento só para a administração do sistema.
- **B6**: dono de grupo não adiciona quem tem bloqueio com ele nem quem não tem vínculo com o território do grupo.

### Alterado — entrada direta no território do bairro, sem escolher e sem aprovação (2026-12-06)

- Depois do login, o app entra sozinho no território do bairro onde a pessoa está (localização + OpenStreetMap). Bairro que ainda não existe passa a existir na hora, como filho do município do IBGE; sem bairro, o município. O mesmo bairro nunca vira dois territórios (`neighborhood_territories`).
- Na entrada pela localização, a primeira pessoa num território vê isso antes de entrar: ninguém se cadastrou como morador ali e ela pode fundar. Pela busca, entra direto e o feed convida a fundar.
- Sem localização: busca de bairros e cidades pelo nome (cidade do IBGE que ainda não está no Arah entra na hora).
- Troca de território no cabeçalho do feed: perto de você (com localização) e a mesma busca. O nome do território atual não depende mais da lista dos 50 primeiros.
- API: `POST journeys/onboarding/locate` e `GET journeys/onboarding/search-places`. O desenho de território saiu da entrada do app.
- Spec `F14-entrada-por-bairro`; testes `TerritoryEntryServiceTests`, `TerritoryEntryApiTests` e `territory_entry_test.dart` (entrada e troca de território).

### Segurança — login, sessão e webhooks (2026-12-08)

Correções da auditoria de 08/12 (spec `SEC-auditoria-2026-12`), parte 2:

- **M1**: o limite de pedidos de quem não está logado passa a ser por IP real do cliente (o BFF informa o IP com uma chave compartilhada; no Cloud Run, o último IP do `X-Forwarded-For`), não um balde só para todos. Cinco senhas erradas seguidas travam aquele e-mail por 15 minutos, de qualquer IP; `2fa/verify` e `2fa/recover` entram no limite de autenticação.
- **M2**: o desafio do 2FA fica no banco (`two_factor_challenges`), vale em qualquer instância, uma vez só, e cai depois de 5 códigos errados.
- **M6**: conta com senha confirma o e-mail (link assinado, 72 h) antes de publicar, vender, pedir residência ou fundar; a API responde 403 `email_not_confirmed` e o app mostra o aviso com "Reenviar link". Contas existentes e contas Google contam como confirmadas. Exigência ligada por `Auth:EmailConfirmation:Required` (no piloto, só quando houver SMTP).
- **M7**: webhooks do Stripe e do Mercado Pago sem segredo configurado só aceitam eventos em desenvolvimento; o Mercado Pago confere a assinatura no formato atual (`ts`, `v1`, manifesto com `data.id` e `x-request-id`).
- **B3**: token de acesso de 15 minutos; "Sair" encerra o refresh token no servidor; "Sair de todos os aparelhos" (Configurações) e a troca de senha invalidam também os tokens de acesso já emitidos.
- Testes: `RateLimitPartitionTests`, `TwoFactorChallengeTests`, `EmailConfirmationTests`, `SubscriptionWebhookSignatureTests`, `SessionRevocationTests` e `email_confirmation_signal_test.dart`.

### Adicionado — curadoria valida lugares e alertas no app (2026-12-06)

- Gestão ganhou "Lugares e alertas para validar": lista os lugares sugeridos no mapa (com quantos moradores confirmaram) e os alertas pendentes do território, com Aprovar e Recusar. A API já tinha os dois `PATCH .../validation`, mas nenhuma tela os usava; sugestões ficavam paradas em "sugerido".
- API: lugar validado passa a ser público (antes continuava só para moradores e o visitante não o via).
- Testes: `curation_validations_test.dart` (fila e decisão) e `MapServiceEdgeCasesTests.ValidateAsync_Validated_MakesThePlaceVisibleToVisitors`.

### Segurança — mídia e app web (2026-12-08)

Correções da auditoria de 08/12 (spec `SEC-auditoria-2026-12`), parte 3:

- **M5**: `GET media/{id}` e `media/{id}/info` exigem login e só abrem para quem pode ver o dono da mídia: quem enviou, participante ativo da conversa, quem vê o post (publicado; "só moradores" exige ser morador). Quem não pode recebe 404. O link assinado do download direto vale 15 minutos; os links nas respostas valem 2 h (antes 24 h) e ficam no cache por 1 h.
- **B4**: o upload confere os primeiros bytes do arquivo contra o tipo declarado (JPEG, PNG, WebP, MP4/MOV, MP3, WAV, OGG).
- **B5**: o app web sai com `Content-Security-Policy`, `X-Frame-Options: DENY`, `X-Content-Type-Options: nosniff`, `Referrer-Policy` e `Permissions-Policy` (`deploy-web-hosting.py`); o teste de fumaça confere os cabeçalhos e a foto sem login.
- Testes: `MediaAccessTests`, `MediaControllerTests` (401 sem login) e `MediaContentSniffingTests`.

### Segurança — dependências e code scanning (2026-12-08)

- Todos os alertas abertos do Dependabot e do Trivy corrigidos nos `package-lock`: `undici` 6.29.2 (raiz), `sharp` 0.35.6 (wiki e portal), `glob` 15 (wiki, portal, devportal), `minimatch`, `picomatch`, `flatted`, `postcss-selector-parser`, `ajv`, `zod` (wiki) e `ws` 8.23.1 (devportal). Cada pacote transitivo vulnerável sobe só dentro da própria versão maior quando há correção nela. Jest 30 no wiki, portal e devportal: a cobertura do Jest 29 (`test-exclude` 6) não funciona com o `glob` corrigido.
- `scripts/security/npm-audit-fix.mjs`: escolhe a maior versão corrigida de cada pacote do `npm audit` e grava os `overrides`.
- CodeQL (DOM text reinterpreted as HTML) no kit de design: a prévia da foto é desenhada num canvas a partir dos pixels; o arquivo escolhido não vira `src` de `<img>` e SVG deixou de ser aceito.

### Corrigido — mapa vazio no Postgres: tabelas do feed nunca criadas (2026-12-06)

- `post_geo_anchors` e `post_assets` são usadas pelo módulo de feed, mas nenhuma migração as criava (só as migrações do `ArahDbContext` rodam). No piloto, `GET map/pins` respondia 500 ("relation post_geo_anchors does not exist") e o mapa ficava sem pontos. A migração `20261206120000_CreatePostGeoAnchorsAndPostAssets` cria as duas. Conferidas as 107 tabelas mapeadas pelos módulos: eram as únicas faltando. Relatado no teste do piloto (pin no mapa).

### Corrigido — mapa abria longe do território e sugestão de visitante sumia (2026-12-06)

- App: o mapa abre no território escolhido; a posição do usuário só vale quando ele está dentro dele (antes abria onde a pessoa estava, sem contorno nem pontos à vista). O mapa se reposiciona quando o contorno chega, e o ponto sugerido precisa cair dentro do contorno.
- API: quem sugere um lugar sempre o vê no mapa. A sugestão nasce só para moradores, então o visitante que sugeria via "cadastrado" e o ponto sumia.
- Relatado no teste do piloto.

### Corrigido — "cadastrado", mas o registro não aparecia (cache do BFF) (2026-12-06)

- O BFF guardava cada GET por até 90 s (mapa, território, vínculo, feed…) e nada limpava esse cache depois de uma escrita. O app dizia "cadastrado" e a lista seguinte vinha velha. Agora toda escrita aceita pela API (POST, PUT, PATCH, DELETE 2xx) descarta o cache inteiro, e a leitura seguinte vai à API. Relatado no teste do piloto (ponto no mapa).

### Corrigido — pedido e aceite de conexão não avisavam a outra pessoa (2026-12-06)

- `ConnectionService` publicava o evento depois do commit; o aviso entra no outbox, que só é gravado no commit, então no Postgres a mensagem nunca era salva. Agora publica antes de gravar. Achado ao popular o território de demonstração do piloto.

### Corrigido — busca do marketplace voltava 409 no Postgres (2026-12-06)

- A busca combinada (lojas e itens) rodava as duas consultas em paralelo no mesmo `DbContext`, o que o EF recusa ("A second operation was started on this context"). Agora roda uma depois da outra. Achado ao popular o território de demonstração do piloto.

### Corrigido — visitante era deslogado ao abrir telas restritas (401 em vez de 403) (2026-12-06)

- 33 verificações de permissão (alertas, bens do território, criar post sem ser morador, validar ponto no mapa, mídia, moderação, recursos, verificações e admin) respondiam 401 a um usuário logado. O app trata 401 como sessão expirada e faz logout: um visitante que abria Alertas era jogado para fora do app. Agora a resposta é 403 e a sessão continua.
- Histórico de atividade do usuário consultava eventos e participações em paralelo no mesmo `DbContext` (mesmo erro da busca do marketplace); agora em sequência.

### Corrigido — avisos do app nunca chegavam à caixa de entrada (2026-12-06)

- O despachante do outbox gravava só o `ArahDbContext`; o aviso fica no `DbContext` do módulo de notificações e se perdia, com a mensagem marcada como processada. Agora cada mensagem tem escopo próprio e grava pela unidade de trabalho (todos os módulos) antes de marcar como processada. Achado ao popular o território de demonstração do piloto: nenhum dos 7 usuários tinha aviso.

### Corrigido — votações nasciam em rascunho e ninguém conseguia votar (2026-12-06)

- Não havia endpoint para abrir uma votação (`Voting.Open()` só era chamado nos testes), então toda votação ficava em rascunho e o voto voltava 400 ("Voting is not open"). Agora a votação abre ao ser criada quando não tem início marcado ou o início já passou; com início no futuro, abre no primeiro voto a partir dessa hora. Achado ao popular o território de demonstração do piloto.

### Corrigido — app deslogava depois de 1 h de uso (2026-12-06)

- O token de acesso dura 1 h e o app só renovava ao abrir; no primeiro pedido depois disso a API respondia 401 e o app fazia logout. Agora o 401 de um pedido logado renova o acesso com o refresh token (uma renovação só, mesmo com vários pedidos ao mesmo tempo) e repete o pedido; só desloga se a renovação falhar.

### Corrigido — morador não conseguia abrir loja no marketplace (2026-12-06)

- A regra exige `MembershipSettings.MarketplaceOptIn`, mas nada na API ligava essa opção (só os testes), então só a curadoria criava loja. Agora abrir a própria loja faz o opt-in do morador verificado, em território com marketplace ligado (`MembershipAccessRules.OptInToMarketplaceAsync`). Visitante e morador sem verificação continuam sem loja. Achado ao popular o território de demonstração do piloto.

### Corrigido — criar evento ou ponto no mapa dava erro 500 no Postgres (2026-12-06)

- `territory_events` e `map_entities` não tinham valor padrão para `RowVersion` (NOT NULL) e o EF não envia essa coluna no INSERT. A migração `20261206010000_DefaultRowVersionEventsAndMap` passa a gerar o valor no banco, como já era feito em memberships e posts. Achado ao popular o território de demonstração do piloto.

### Adicionado — curadoria liga os recursos do território pelo app (2026-12-06)

- Território novo nasce sem nenhum recurso ligado, e não havia tela para ligar: mercado, chat, conexões e fotos ficavam inacessíveis pelo app num território fundado do zero. Nova tela **Recursos do território**, na Gestão da curadoria, liga e desliga cada recurso (`territories/{id}/features`). Achado na varredura pedida após o teste do piloto.

### Adicionado — versão web do app no Firebase Hosting gratuito (2026-12-05)

- `infrastructure/gcp-free/deploy-web-hosting.py` publica o `arah-web.zip` da última release no Firebase Hosting do projeto (plano gratuito), pela API REST com o token do `gcloud`, sem `firebase-tools` nem chave guardada. Rotas da SPA voltam para o `index.html`.
- O build web do CD passa a usar o mesmo BFF do APK (`ARAH_BFF_BASE_URL`), em vez de apontar para localhost quando `BFF_BASE_URL` não está definida.

### Corrigido — versão web do app bloqueada pelo BFF fora de localhost (2026-12-05)

- O BFF só aceitava chamadas do navegador vindas de localhost. Agora aceita também as origens HTTPS exatas de `Bff:AllowedOrigins` (ex.: o site onde a versão web do app for publicada). Apps Android/iOS não são afetados.

### Identidade visual — Território Vivo (2026-12-05)

- Conceito 04 aprovado: marcador territorial e asa-folha. Matriz SVG, variantes e seis estudos preservados.
- Ativos de login, cabeçalhos, watermark, PWA, favicon, portal, wiki e DevPortal derivados da mesma forma; geração de ícones nativos no pipeline.
- Sem mudanças funcionais ou nos tokens semânticos. Validação de CI e aparelhos ainda pendente.

### Corrigido — escolher território no primeiro acesso (app) (2026-12-05)

- **Permissões declaradas**: o build Android não declarava localização (nem notificações no Android 13+); o pedido de GPS falhava sem aparecer e a tela "Selecionar território" ficava carregando para sempre. Novo `tool/configure_platform_permissions.py` (com testes) declara internet, rede, localização aproximada/precisa e notificações no Android e os textos de localização, câmera e galeria no iOS. Câmera e galeria usam o seletor do sistema (sem permissão própria no Android); o app não grava áudio, então microfone não é pedido.
- **Sem localização dá para escolher**: o onboarding mostra todos os territórios ativos quando não há GPS (negado, indisponível ou ainda não dado). Antes só havia o aviso para ativar a localização.
- **Carregamento que não terminava**: erro de plataforma ao pedir localização vira "sem localização" em vez de deixar o indicador girando.
- **Botão voltar**: sair da conta falhava sem Firebase configurado (`FirebaseAuth.instance` lança "no-app") e o botão não fazia nada; agora a sessão sempre é encerrada.

### Documentação — estado atual do projeto (2026-12-05)

- README, `docs/README.md`, `00_INDEX.md` e `STATUS_FASES.md` reescritos com o que o app faz hoje (conta, território, feed/eventos/mapa/conversas, mercado, funções da comunidade, design e operação do piloto). Tudo marcado como ainda não testado ao vivo.
- Documentos funcionais 15–19 passam a "1ª entrega no app"; novos `24_ENTREGAS`, `25_BEM_ESTAR` e `26_GESTAO_FINANCEIRA_TERRITORIO`.
- Backlog de fases (`backlog-api/README.md` e cabeçalhos de FASE9, 11, 13, 14_8, 20, 21), roadmap e backlog de produto, `PLATFORM_STATE`, `EXECUTIVE_CANVAS` e matriz API × BFF × App atualizados.
- `API.md`, autenticação (`60_01`), resumo de endpoints e índice da API com as rotas reais (cadastro, sessões, recuperação de senha, exportação/exclusão e funções da comunidade). `LGPD_COMPLIANCE.md` descreve a exportação e a exclusão completas.
- 87 análises, planos e relatórios antigos movidos para `docs/_archive/`; o caminho antigo vira um aviso com link para o novo lugar.
- ~600 links relativos quebrados corrigidos nos documentos vivos. Novo `scripts/agents/check_doc_links.py` (com testes) e `scripts/harness/docs-links-check.sh` no harness da spec `agent-operation-harness` (AC-AG-6) para não voltarem a quebrar.

### Operação — Firebase do piloto e teste de fumaça (2026-12-05)

- Firebase adicionado ao projeto `arah-piloto` (sem Google Analytics), apps Android e Web registrados; a API do piloto confere os tokens do login com Google desse projeto.
- `smoke-test.sh`: saúde, login social sem token recusado, cadastro, envio e leitura de foto no Cloud Storage e exclusão da conta de teste. Primeira execução no piloto: tudo OK.
- `firebase-public-config.sh`: imprime a configuração pública dos apps Firebase.
- Backup do piloto corrigido: a conta da VM precisava também de leitura no bucket (o `gcloud storage cp` consulta o objeto antes de gravar). Backup manual conferido no bucket; `grant-admin.sh` dá administrador a uma conta já cadastrada.

### Documentação — como testar o app do piloto (2026-12-05)

- README com o passo a passo para baixar o APK mais recente, instalar no Android, criar conta e reportar problemas, e o que esperar do ambiente de teste.

### Planejamento — TE-00/TE-01 e piloto custo zero (2026-12-05)

- Matriz de evidência código × proposta, revisão arquitetural (lacunas, ACs refinados, nova ordem do backlog) e proposta de piloto gratuito para 1–3 territórios numa célula (TE-25), mais o item de domínio do implementador (TE-26). Nada implementado ou implantado por este item. [Matriz](./handoff/territorial-expansion/EVIDENCE_MATRIX.md) · [Revisão](./handoff/territorial-expansion/REVIEW.md) · [Piloto](./handoff/territorial-expansion/FREE_TIER_PILOT.md).

### Planejamento — Expansão territorial como serviço (2026-12-05)

- Handoff proposto: células gerenciadas, Core durável, ativação sem terminal, isolamento, roteamento, cockpits, operação, negócio e federação progressiva. Backlog TE-00…24 e spec draft vinculados às fases existentes, sem marcar código ou go-live como concluídos. [Handoff](./handoff/territorial-expansion/README.md).

### Segurança — login social exige identidade conferida no Firebase (2026-12-05)

- `POST /api/v1/auth/social` emitia sessão para qualquer `authProvider` + `externalId` informados, sem conferir nada: quem soubesse o identificador de outra pessoa entrava na conta dela. Agora, com `Auth:Firebase:ProjectId` configurado, o pedido precisa trazer o `idToken` do Firebase Authentication; a API confere assinatura (chaves públicas do Google), projeto, emissor e validade, e usa a identidade do token (o e-mail só se estiver verificado). Em produção sem projeto configurado o login social responde 503; login por e-mail e senha não muda.
- App: o login com Google envia o `idToken`.

### Operação — APK aponta para o ambiente publicado (2026-12-05)

- O CD passa `BFF_BASE_URL` (variável do repositório `ARAH_BFF_BASE_URL`) ao build Android/iOS. Antes o APK publicado nas releases apontava para `localhost` e não funcionava num celular. Variáveis vazias deixam de ser enviadas como define vazio.

### Testes — Entregas e hospedagem sob concorrência (2026-12-05)

- **Entregas**: seis entregadores aceitando o mesmo pedido ao mesmo tempo, só um leva e quem pediu recebe um aviso; só quem aceitou retira e entrega, sem pular etapa; pedido cancelado não é aceito.
- **Hospedagem**: seis reservas automáticas das mesmas noites ao mesmo tempo, só uma confirma; quem hospeda aceitando pedidos que se cruzam ao mesmo tempo, só um segura as noites; pedido no passado, longe demais, sem noites ou em hospedagem pausada é recusado.

### Território — Gestão financeira nomeada pela curadoria (2026-12-05)

- **Antes**: saldo, receitas, despesas, repasses consolidados e configuração de repasses do território só abriam para o administrador do sistema.
- **Agora**: a curadoria nomeia moradores verificados para a gestão financeira do território (nova capacidade `FinancialManager`). Quem está na gestão vê esses números e ajusta os repasses; a curadoria nomeia e tira, mas não vê os números; a própria pessoa pode sair. O administrador do sistema continua vendo tudo.
- **API**: `GET territories/{id}/finance` (resumo do período: vendas pagas, valor, taxa, divisão e saldo da plataforma; `days` opcional), `GET|POST territories/{id}/finance/managers`, `GET …/managers/candidates?q=` e `DELETE …/managers/{userId}`. As rotas antigas (`platform-financial`, `payout-config`, `payouts/consolidated`) passam a aceitar a gestão financeira.
- **Limite**: até `TerritoryFinance__MaxManagers` pessoas (padrão 3), garantido mesmo com nomeações ao mesmo tempo. Período padrão `TerritoryFinance__OverviewDays` (30) e máximo `TerritoryFinance__MaxOverviewDays` (366); valores inválidos impedem a API de subir.
- **App**: "Finanças do território" em Serviços → Governança, só para a curadoria e a gestão: números do período (7, 30 ou 90 dias), divisão da taxa, saldo e a lista da gestão, com "Nomear morador" para a curadoria e "Sair da gestão" para quem está nela.

### App — Links abrem o app instalado (2026-12-05)

- **App Links (Android) e Universal Links (iOS)**: os links dos e-mails (pedido, evento, alerta, nova senha) e o QR de "Receber" da carteira abrem o app instalado; sem o app, abrem o site.
- **Configurável**: domínio e dados públicos de assinatura vêm das variáveis do repositório `APP_LINK_HOST`, `APP_LINK_ANDROID_SHA256` e `APP_LINK_IOS_TEAM_ID`. O CD aplica no Android e no iOS com `tool/configure_app_links.py` e, no novo job App Web, gera o site com `.well-known/assetlinks.json` e `apple-app-site-association` (artefato `arah-app-web`, também na release); publicar esse site no domínio é o passo manual. Sem `APP_LINK_HOST`, nada muda. Passo a passo em `docs/ops/APP_LINKS.md`.
- **Rotas**: no app, caminhos de link sem tela própria vão para a seção mais próxima (`/events/{id}` → Eventos, `/orders/{id}` → Mercado, `/alerts/{id}` → Alertas), também quando o app já está aberto.
- **Valores inteiros**: o cartão do topo mostra só a contagem de vendas; vendido, taxa e divisão aparecem em reais inteiros no detalhe (antes o valor do cartão era cortado).

### Corrigido — fotos e anexos em armazenamento S3 compatível fora da AWS (2026-12-05)

- Com `ServiceUrl` configurado (Google Cloud Storage, Cloudflare R2, MinIO), o envio deixa de usar upload em blocos com checksum e cabeçalhos de ACL/criptografia por objeto, que esses provedores recusam. Na AWS nada muda. Necessário para o piloto gratuito.

### Operação — roteiro do piloto gratuito no Google Cloud (2026-12-05)

- `infrastructure/gcp-free/`: passo a passo (rede privada, segredos, VM e2-micro com Postgres e backup horário no Cloud Storage, Artifact Registry com limpeza, Workload Identity Federation, agendador e restore) e workflow manual `deploy-gcp-free.yml` (confirmação `DEPLOY`, ambiente com aprovação, imagens por digest, sem chave estática). Nada é criado na nuvem pelo CI.
- Exige armazenamento S3 compatível (Cloudflare R2 recomendado) para fotos e anexos, porque o disco do Cloud Run é temporário; o backup só é publicado depois de validado. TE-25.3.

### Corrigido — lembrete de evento enviado em dobro (2026-12-05)

- O lembrete de 24 h buscava eventos numa janela de 2 h e rodava a cada 1 h, então cada participante recebia o mesmo e-mail duas vezes. Agora cada execução trata só o trecho seguinte ao anterior (`[início, agora + 24 h)`). Se a fila de e-mail recusar ou der erro, a próxima execução recomeça no evento que falhou e só manda para quem ficou sem lembrete. Num reinício do processo, a primeira janela volta a ser de 1 h. TE-25.8.

### Operação — tarefas periódicas acionáveis por agendador (2026-12-05)

- As seis tarefas periódicas da API (outbox de avisos, fila de e-mails, repasses, renovação de assinaturas, lembretes de evento e novas tentativas de estorno do bem-estar) passam a ter um modo `BackgroundJobs:Mode=Scheduled`: em vez de rodarem em laço, executam quando um agendador chama `POST /api/v1/internal/jobs/run` com o header `X-Arah-Jobs-Token`. Cada tarefa respeita seu intervalo, uma execução por vez. Serve para hospedar a API em plataformas que escalam a zero (Cloud Run + Cloud Scheduler). O padrão (`InProcess`) não muda.
- O laço do outbox deixa de derrubar o processo quando o banco falha: registra o erro e tenta no ciclo seguinte. TE-25.4.

### Segurança operacional — produção exige banco durável (2026-12-05)

- A API recusa subir em `Production` com `Persistence:Provider` diferente de `Postgres` ou sem `ConnectionStrings:Postgres`. Antes, a falta da variável caía em InMemory e os dados sumiam no reinício. Staging, Development e Testing não mudam. Primeiro passo do piloto gratuito (TE-25.1, proposto no PR #576).

### Conta — Sessões que sobrevivem ao deploy (2026-12-05)

- **Antes**: as sessões (refresh tokens) ficavam na memória da API. Cada deploy ou reinício deslogava todo mundo, e com duas instâncias a renovação falhava quando caía na outra.
- **Agora**: com `Persistence__Provider=Postgres`, ficam na tabela `refresh_tokens` (só o hash do token, a pessoa e a validade). Usar o token o apaga na mesma instrução, então dois pedidos de renovação ao mesmo tempo não renovam duas vezes. A validade segue `RefreshToken__RefreshTokenValidity` (padrão 7 dias).
- **Encerrar sessões**: trocar a senha e excluir a conta encerram todas as sessões da pessoa, em qualquer aparelho e instância. Renovar com uma sessão encerrada, vencida ou já usada responde 401 (antes 400).

### Mercado — Dinheiro sem corrida (2026-12-05)

- **Um estorno por vez**: dois pedidos de estorno ao mesmo tempo (dois cliques, ou o aviso do provedor repetido) não devolvem o dinheiro duas vezes. A cobrança fica travada enquanto o estorno corre, e quem chega depois relê a cobrança já estornada. Vale para o mercado, para Pix pago em pedido cancelado e para o bem-estar.
- **Confirmação e estorno do mesmo pedido nunca juntos**: a confirmação do pagamento segura o pedido até registrar a venda da loja, então um estorno não cai entre o "pago" e a venda (o que deixaria a venda estornada pronta para repasse).
- **Repasse e estorno do mesmo pedido nunca juntos**: o repasse trava os pedidos do lote e relê a lista; um pedido estornado nesse meio-tempo não entra.
- **Pagar e cancelar ao mesmo tempo**: o pedido só vira "pago" se ainda estiver esperando pagamento, e só é cancelado se ainda não foi pago. Se a exclusão de conta cancelar o pedido enquanto o Pix é conferido, o dinheiro volta para quem pagou.
- A trava usa o próprio Postgres (`pg_advisory_lock`), então vale entre várias instâncias da API sem configuração nova.

### Conta — Recuperação de senha que funciona (2026-12-05)

- **Antes**: o e-mail de "esqueci minha senha" trazia um link com um código que não era guardado em lugar nenhum, e não havia como trocar a senha com ele.
- **Agora**: o link é assinado pelo servidor (chave do deploy) e carrega a conta e a validade. Vale uma vez só: a assinatura inclui a senha atual, então depois da troca ele para de funcionar. Funciona em qualquer instância da API, sem guardar nada.
- **API**: `POST /api/v1/auth/reset-password` com e-mail, código e senha nova. Link vencido, alterado, de outra conta ou já usado: 400 com a mesma mensagem. Trocar a senha encerra as sessões abertas (os refresh tokens deixam de valer).
- **App**: "Esqueci minha senha" no passo da senha e a tela "Nova senha", que abre pelo link do e-mail (já preenchida) ou aceita o código colado. Link vencido oferece "Enviar outro link".
- **Sem corrida**: a troca é feita sob trava por pessoa, então dois envios do mesmo link ao mesmo tempo trocam a senha uma vez. Senha nova só de espaços é recusada.
- Só contas com senha recebem o link; quem entra com Google recupera o acesso pelo Google. A resposta a quem pede é sempre a mesma.
- **Links de e-mail abrem no app**: no app web, os links chegavam como caminho (`/events/…`, `/orders/…`, `/reset-password?…`) e caíam no início. Agora abrem a tela certa (ou a seção mais próxima). O servidor web precisa devolver o app para esses caminhos.
- Configurável: `Auth__PasswordReset__TokenTtlMinutes`, `Auth__PasswordReset__MinPasswordLength`, `Auth__PasswordReset__ResetUrlBase` (padrão `{BaseUrl}/reset-password`) e `Auth__PasswordReset__SigningKey` (padrão: a chave do JWT).

### Mercado — Estoque, e-mail de pedido no momento certo e endereço configurável (2026-12-05)

- **Estoque opcional por produto**: a loja informa quantas unidades tem (em branco = não controla).
  - O carrinho e o pedido não aceitam mais do que sobra, descontando os pedidos ainda não pagos feitos nos últimos `Marketplace__CheckoutHoldMinutes` minutos (padrão 30).
  - O pagamento confirmado baixa as unidades de forma atômica (duas confirmações ao mesmo tempo não vendem a mesma unidade). Se a unidade acabou enquanto o Pix esperava, o pedido é cancelado e o pagamento devolvido. Zerado, o produto fica "Esgotado" e volta a ficar à venda quando há reposição ou estorno.
  - No app: campo "Estoque" no cadastro do produto e "Restam N" ou "Esgotado" no detalhe, na lista da loja e na grade do Mercado. Na grade, o produto esgotado não mostra o botão de pôr na sacola. API: `PUT items/{id}/stock`.
- **E-mail de pedido confirmado só depois do pagamento**: antes ele saía na criação do pedido, ainda esperando o Pix, e numa tarefa solta que podia se perder. Agora sai na confirmação, pela fila, dentro da requisição. O e-mail de boas-vindas e o de recuperação de senha também deixaram de rodar soltos.
- **Endereço do app configurável**: os links de e-mail e avisos vêm de `BaseUrl` no deploy. Não há mais `https://Arah.com` escrito no código, e um valor inválido impede a API de subir.
- **Chaves por território**: `PostEditingDisabled` trava a edição de posts no território. Imagem e áudio no chat seguem `ChatMediaImagesEnabled` e `ChatMediaAudioEnabled`, além da configuração de mídia.

### LGPD — Exclusão e exportação cobrem o app inteiro (2026-12-05)

- **Excluir a conta fecha o mercado e os eventos**: as lojas saem do ar e param de receber pagamento, os produtos são arquivados, os pedidos ainda não pagos (feitos pela pessoa ou para as lojas dela) são cancelados e os eventos futuros que ela organiza são cancelados. A foto de perfil sai do armazenamento. Se o armazenamento falhar, a exclusão para e pode ser repetida.
- **Vendas pagas primeiro**: com vendas pagas esperando repasse, a exclusão é recusada com aviso, para o dinheiro não ficar sem destino. A pessoa conclui ou estorna as vendas e tenta de novo.
- **Login revogado**: depois da exclusão, o token e a renovação emitidos antes deixam de valer (401), então nenhum pedido feito depois da exclusão é aceito. O prefixo das contas excluídas fica reservado e nenhum login novo pode usá-lo.
- **Pagamento depois do cancelamento**: se um Pix de pedido cancelado for pago depois, o dinheiro volta a quem pagou. Se o provedor falhar, o aviso é reenviado.
- **Exportação completa**: além das funções da comunidade, a exportação traz mensagens enviadas, lojas, produtos, pedidos (como compradora e como vendedora), pontos sugeridos no mapa, arquivos enviados e assinaturas (`platform` no JSON).

### Segurança — Transações do mercado, estorno real e verificação em duas etapas (2026-12-05)

- **Transações exigem login e dono**: cotação, recibo, pagar, confirmar e estornar (`api/v1/transactions/*`) só respondem a quem comprou, à loja que vendeu (conforme a rota) ou ao administrador do sistema. Para os demais o pedido não existe (404). Antes, qualquer pessoa sem login podia estornar uma venda paga.
- **Estorno devolve o dinheiro**: o estorno do mercado agora pede a devolução ao provedor de pagamento, na cobrança do pedido, antes de reverter o livro-caixa. Se o provedor recusa, nada muda e a loja tenta de novo (502). Se a devolução já aconteceu numa tentativa anterior, só o livro-caixa é revertido. Só a loja (ou o administrador) estorna. A cobrança do gateway passa a ficar guardada no pedido (`checkouts.GatewayPaymentId`).
- **2FA**: desligar a verificação em duas etapas exige um código do app autenticador ou de recuperação.
- **Repasses do território**: o consolidado (`territories/{id}/payouts/consolidated`) exige login de administrador do sistema.

### Adicionado — Bem-estar completo: pedidos ao espaço, horários recorrentes, avaliações, fotos e LGPD (2026-12-05)

- **Pedido ao espaço**: quando um profissional marca o serviço num espaço aberto a outros, quem cuida do espaço recebe um pedido. Ele aceita ou recusa, e o profissional é avisado. Antes do aceite, não dá para abrir horários ali, e trocar de espaço refaz o pedido. Esse passo pode ser desligado com `Wellness__RequireSpaceApproval=false`.
- **Horários que se repetem**: o profissional abre um horário e o repete toda semana, até `Wellness__MaxRecurringWeeks`. As semanas que cruzam com outro horário ou passam do limite ficam de fora, e o app diz quantas foram.
- **Avaliações**: depois do atendimento, quem participou dá nota de 1 a 5 com comentário, uma vez por agendamento. O prazo é `Wellness__ReviewWindowDays`. O serviço mostra a média, e avaliações de pessoas bloqueadas não aparecem.
- **Fotos e vídeo** em espaços e serviços.
- **LGPD**: a exportação de dados inclui o bem-estar. Ao excluir a conta, espaços e serviços saem do ar e horários e vagas futuras são cancelados (com reembolso e aviso). As avaliações da pessoa são apagadas. Todos os horários futuros são cancelados, mesmo os abertos além da janela de publicação atual.
- **Agenda do espaço**: um horário continua na agenda do espaço onde foi aberto, mesmo que o serviço mude de espaço depois.
- **Exclusão segura**: se algum horário ou vaga não puder ser cancelado na hora, a conta não é anonimizada e a pessoa tenta de novo. Um horário que chegue depois que o serviço saiu do ar não entra.
- **Pedidos e avaliações em páginas**: a lista de pedidos do espaço e as avaliações do serviço carregam mais sob demanda. A média não conta avaliações de quem a pessoa bloqueou. Responder um pedido que mudou enquanto a tela estava aberta dá aviso em vez de gravar por cima.
- **Serviços antigos**: os que já estavam no espaço de outra pessoa ficam como aceitos na migração.

### Adicionado — Bem-estar: espaços, profissionais, agenda e pagamento (2026-12-05)

- **Espaços com agenda**: moradores verificados cadastram estúdios, salas e casas holísticas. Um espaço aberto a outros profissionais recebe os serviços deles, e os horários aparecem na agenda do espaço.
- **Profissionais e serviços**: aula, sessão ou vivência, individual ou em grupo. Cada serviço define duração, vagas, preço por pessoa e quem pode agendar (só moradores, ou também visitantes). Também define a forma de pagamento (gratuito, Pix pelo app ou no local) e até quando dá para cancelar com reembolso.
- **Agendar**: o profissional abre horários. Moradores, e visitantes quando o serviço permite, agendam em dois passos: serviço e horário, depois a confirmação. Pago pelo app, a vaga fica guardada enquanto o Pix não cai, e "Já paguei" confirma. Duas pessoas nunca ficam com a última vaga.
- **Cancelar e reembolso**: dentro do prazo do serviço, o valor volta. Fora do prazo, a pessoa cancela sem reembolso. Quando o profissional cancela uma vaga ou o horário, todos recebem o valor de volta e são avisados.
- **Recebimentos**: com o provedor de pagamento ligado, a cobrança é dividida. A parte do profissional (o valor menos a taxa) vai direto para a conta de recebimento dele, e sem essa conta ligada o app não cobra. Na tela, ele vê o que está a liberar e o que já foi liberado depois do atendimento.
- **Estornos garantidos**: um Pix que cai depois de um cancelamento é estornado. Se o provedor recusa um estorno na hora, um worker tenta de novo mais tarde.
- **Configurável no deploy** (`Wellness__*`): taxa da plataforma, prazos de cancelamento, tempo da vaga guardada, antecedência, tetos de vagas, duração e preço, liberação do repasse, visitantes e categorias sugeridas.
- **API**: `api/v1/wellness` (espaços, serviços, horários, agendamentos, recebimentos). O aviso do provedor de pagamento também confirma agendamentos. O pagamento continua simulado até o Asaas ser configurado.

### Adicionado — Proposta de território conferida pela curadoria local (2026-12-04)

- **Quem conhece o lugar decide**: uma proposta de território desenhada no mapa dentro de um município que já é território ativo entra na fila de Gestão da curadoria desse município, com nome e lugar.
- **Decisão**: aprovar deixa o território ativo, e a primeira pessoa pode fundá-lo. Recusar deixa a proposta inativa, com o motivo. Quem propôs recebe o aviso nos dois casos.
- **Sem território-mãe ativo**: a administração da plataforma continua decidindo. Se ela decidir antes, a proposta sai da fila da curadoria e quem propôs também é avisado.
- **API**: `POST api/v1/territories/{id}/territory-proposals/{workItemId}/decide` (curadoria do território-mãe).

### Adicionado — Push de verdade pelo Firebase (2026-12-04)

- **Push no Android e no iOS**: todo aviso que entra em Avisos também chega como push nos aparelhos da pessoa. Tocar no push abre o assunto, com o mesmo destino do aviso. Com o app aberto, a lista de avisos se atualiza.
- **Token real**: o app registra o token do Firebase Cloud Messaging (antes registrava um código inventado) e o novo, quando o Firebase troca. Se outra conta entra no mesmo aparelho, o token passa para ela. Token que o Firebase diz não existir mais (app desinstalado) desativa o aparelho.
- **API**: provedor do FCM HTTP v1 (conta de serviço assinando o JWT, token de acesso guardado até perto de expirar). O outbox manda o push depois de gravar o aviso, então uma nova tentativa da mensagem não repete o push. Tipos configurados só para o app não viram push.
- **Corrigido**: o registro de aparelhos não era gravado no Postgres (faltava o commit). Sair da conta agora tira o aparelho do push dela.
- **Configuração**: conta de serviço só no deploy da API (`Firebase__ServiceAccountJsonBase64`); configuração pública do app nas variáveis do repositório, passada ao build pelo CD. Sem elas, o push fica desligado e nada mais muda. Guia em `docs/ops/PUSH_FIREBASE.md`. A web fica para depois.

### Adicionado — KYC comercial: cadastro fiscal da loja (2026-12-04)

- **Cadastro fiscal em Minha loja**: CPF (pessoa física) ou CNPJ (MEI ou empresa) com os dígitos conferidos, nome ou razão social, município do ISS (código IBGE, já preenchido com o do território), regime e CNAE opcional. Só a dona da loja vê esses dados; eles não aparecem na loja.
- **Gate de venda**: num território com o pacote fiscal do Brasil ativo, a loja só publica produtos à venda, liga pagamentos e recebe pedidos pagos depois que o cadastro é aprovado. Antes disso, um item no carrinho vira pergunta para a loja. Sem pacote ativo, nada muda.
- **Conferência**: a administração da plataforma vê a fila, aprova ou recusa com motivo, e a loja é avisada. Enviar dados novos volta para a conferência; reenviar os mesmos dados não tira a aprovação.
- **LGPD**: o cadastro entra na exportação de dados e é apagado na exclusão da conta.
- **API**: `GET/PUT api/v1/stores/{id}/fiscal-profile` e `api/v1/admin/merchant-fiscal-profiles` (lista, aprovar, recusar), fora do cache do BFF.

### Adicionado — Carteira territorial (2026-12-04)

- **Carteira**: cada membro tem uma carteira na moeda do território, com saldo e movimentações. A moeda nasce dos créditos comunitários que a curadoria dá por contribuições, sempre com o motivo, dentro de um teto mensal e numa lista pública para os membros. Ela circula entre vizinhos por envios.
- **Seguro por construção**: o livro de lançamentos só acrescenta, e nada muda o saldo por fora. Um envio repetido com a mesma chave não lança de novo, e envios e créditos rodam com trava no banco.
- **Nada fixo**: nome, símbolo, teto mensal, máximos por envio e por crédito e os atalhos de valor do app são de cada território. A curadoria ajusta em "Ajustes da moeda"; sem ajuste valem os padrões do deploy (`CommunityWallet__*`). Os padrões são validados na subida da API.
- **App**: carteira no visual do handoff (Enviar em 3 passos, Receber por QR ou link, Adicionar "em breve"), lista pública de créditos, Dar crédito e Ajustes da moeda; os avisos abrem a carteira.
- **API**: `api/v1/community-wallet` (resumo, movimentações, créditos, pessoas, envios, ajustes), fora do cache do BFF.

### Adicionado — Eleição de curadoria (2026-12-04)

- **Novo tipo de votação, "Eleição de curadoria"**: os candidatos são moradores. Ao fechar a votação:
  - as pessoas mais votadas viram curadoras, até o número de vagas (`TerritoryFounding__CuratorSeats`, padrão 3);
  - só entra quem teve voto e ainda mora no território;
  - sem nenhum voto, nada muda.
- **Fundação**: num território em fundação, a eleição encerra a fundação e revoga a curadoria provisória de quem fundou, se ela não for eleita.
- **App**: Governança oferece o novo tipo e explica o efeito. No fim da fundação, o cartão de quem fundou abre a criação já com esse tipo.

### Adicionado — Fundação de territórios novos (2026-12-04)

- **Pessoa fundadora**: num território sem moradores verificados nem curadoria, a primeira pessoa que confirma pela localização que está dentro do contorno funda o território:
  - a residência fica verificada e ela recebe a curadoria provisória, para aprovar os próximos moradores e cuidar da moderação;
  - a fundação dura até o território ter o mínimo de moradores ou até o prazo, os dois configuráveis (`TerritoryFounding__ResidentGoal`, padrão 10; `TerritoryFounding__MaxDays`, padrão 90; `TerritoryFounding__Enabled`);
  - depois vem a eleição de curadoria, e até ela a fundadora segue cuidando;
  - só uma pessoa funda, cada fundação é auditada e os administradores são avisados.
- **App**: o feed convida a fundar ("Ninguém fundou Cunha ainda"). A jornada explica o que é fundar, confirma pela localização e dá as boas-vindas com um convite para copiar. Depois:
  - quem fundou vê "3 de 10 moradores · curadoria provisória até…";
  - os outros veem "Cunha em formação";
  - no fim da fundação aparece "Hora de eleger a curadoria".
- **API**: `GET/POST api/v1/territories/{id}/founding` (fora do cache do BFF). Latitude e longitude são obrigatórias: um campo ausente dá 400, em vez de virar 0.
- **Robustez**: desfazer uma fundação só apaga a daquela curadoria (nunca a de quem fundou depois). Um cadastro de município que falha ao ligar o código do IBGE desativa o território recém-criado. O app mostra "carregando" ou "tentar de novo" enquanto não sabe a situação, em vez de uma recusa, e quem já mora no território não é levado ao pedido de residência pelo cartão "em formação".

### Corrigido — Cadastro do município e conferência de residência (2026-12-04)

- **Conferência pela localização**: agora usa o contorno do território (malha do IBGE ou desenho). Antes media só 5 km até o centro e recusava quem mora longe do centro de um município grande. O raio de quem não tem contorno é configurável (`ResidencyGeo__DefaultRadiusKm`).
- **Um território por município**: o código do IBGE fica ligado ao território. Se duas pessoas cadastrarem o mesmo município ao mesmo tempo, fica o primeiro território.
- **Serviços de geolocalização configuráveis**: endereço e contato do Nominatim e endereços do IBGE (`GeoServices__*`).

### Adicionado — Denúncia de conteúdo nas funções da comunidade (2026-12-04)

- **App**: o "⋯" no detalhe de pedido, oferta, troca, hospedagem, compra coletiva e entrega permite denunciar o conteúdo, ver o perfil, mandar mensagem, denunciar ou bloquear quem publicou. Quem publicou não vê o "⋯".
- **Curadoria**: a fila mostra o que foi denunciado e o motivo (por exemplo, "Hospedagem: Quarto com janela · Motivo: Spam ou golpe"). Antes, toda denúncia aparecia só como "REPORT".
- **API**: `POST api/v1/reports/content/{demand|stay-listing|group-buy|delivery}/{id}`:
  - só membros do território podem denunciar, e nunca o próprio conteúdo;
  - a mesma pessoa não duplica a denúncia;
  - quando a curadoria aprova, o conteúdo sai do ar (pedido cancelado, anúncio pausado, rodada cancelada, entrega ainda não retirada cancelada);
  - não há retirada automática por número de denúncias;
  - o tipo é gravado como número, então não precisa de migração.

### Corrigido — Auditoria de integridade: LGPD nas funções novas e limites por pessoa (2026-12-04)

- **Excluir conta** agora apaga a conta de recebimento (CPF/CNPJ, nome e chave Pix) e encerra o que a pessoa deixou em andamento, com as regras de cada função:
  - pedidos, ofertas e trocas abertos são cancelados, e as ofertas pendentes nos pedidos dos outros são retiradas;
  - rodadas de compra coletiva que ela organizou são canceladas, e ela sai das que entrou;
  - anúncios de hospedagem saem do ar, e pedidos de estadia pendentes ou futuros são cancelados;
  - entregas não retiradas são canceladas, corridas aceitas voltam a ficar abertas e o cadastro de entregador fica indisponível.
  Quem estava do outro lado recebe o mesmo aviso de um cancelamento normal. Estadias já começadas e entregas já retiradas ficam como estão.
- **Exportar dados** passa a incluir conta de recebimento, pedidos, ofertas, compras coletivas, hospedagens, estadias, cadastro de entregador e entregas.
- **Limites de uso** (`auth`, `read`, `write`, `feed`): eram um balde único para o app inteiro (por exemplo, 5 logins por minuto somando todo mundo). Agora são por pessoa logada ou, sem login, por IP. A API autentica antes de limitar. O BFF acrescenta o IP de quem chamou no `X-Forwarded-For`, e a API só usa esse valor com `RateLimiting:TrustForwardedFor` ligado e quando o pedido vem de um IP listado em `RateLimiting:TrustedProxies` (o BFF). Sem essa lista, o cabeçalho é ignorado, e quem chama a API direto não consegue escolher o próprio limite. Em produção, configurar com o IP do BFF.
- As rotas novas que criam ou mudam conteúdo (demandas, compras coletivas, hospedagem, entregas, mídia, Receber pelo Arah, salvos) usam o limite de escrita.
- STATUS_FASES: as tabelas antigas agora avisam que usam a numeração de 2025, e o BFF e as funções já entregues aparecem com o estado certo.

### Adicionado — Entregas entre vizinhos, 1ª entrega (2026-12-04)

- **Entregas** saiu do "Em breve".
- Quem entrega:
  - moradores se cadastram como entregadores ("Quero entregar": a pé, bicicleta, moto ou carro) e ligam ou desligam a disponibilidade;
  - quem está disponível e consegue levar recebe aviso de pedido novo (coisa grande, só de carro);
  - um entregador aceita, e só um; ele retira e entrega, e pode desistir antes de retirar.
- Quem pede:
  - qualquer membro pede uma entrega dizendo onde buscar, onde entregar, o que é, o tamanho e quanto paga (ou a combinar);
  - acompanha o andamento, conversa pela mensagem e pode cancelar até a retirada.
- O pagamento ainda é combinado entre os dois.
- **App**: tela do `DeliveryScreen` do handoff com as abas Pedidos, Entregar e Corridas, os botões "Solicitar entrega" e "Quero entregar", e o detalhe com trajeto, andamento e ações de cada papel. Os avisos de entrega abrem a entrega.
- **API**: `api/v1/deliveries` (lista por `scope`, pedir, aceitar, retirar, entregar, desistir, cancelar) e `api/v1/deliveries/courier`; jornada `deliveries` no BFF, fora do cache. As mudanças de andamento são UPDATEs condicionais, então dois entregadores não pegam a mesma entrega.
- **Banco**: tabelas `courier_profiles` e `delivery_requests` (migração `AddDeliveries`).
- Testes: serviço (cadastro, aviso, aceite único, ordem, desistência, cancelamento, bloqueio); API; app (lista, pedido, cadastro de entregador, retirada, aviso).

### Adicionado — Trocas comunitárias, 1ª entrega (2026-12-04)

- **Trocas** saiu do "Em breve". Funciona assim:
  - o morador publica o que dá e o que quer em troca (sem dinheiro);
  - os vizinhos propõem o que oferecem;
  - quem publicou escolhe a proposta e combina pela mensagem.
  - Fotos e vídeos valem como nos pedidos.
- **App**: Serviços → Trocas abre a lista do `TradesScreen` do handoff, com cartão, "quer: ..." e o botão Propor. Há abas Abertas e Minhas trocas e o botão "Propor uma troca". O formulário pede "O que você dá?" e "O que você quer em troca?", sem valor. No detalhe, a resposta é "Propor troca", sem preço.
- **API**:
  - a direção `Trade` entra nas demandas, com o campo `wants` (obrigatório na troca);
  - o valor em dinheiro é descartado na troca e na proposta;
  - `direction=Trade` lista as trocas (abertas e as minhas), e a lista sem filtro continua só com pedidos e ofertas;
  - os avisos falam de proposta de troca.
- **Banco**: coluna `Wants` em `demands` (migração `AddDemandWants`).
- Testes: serviço (lista própria, "quer" obrigatório, proposta sem preço); app (lista, proposta e formulário).

### Adicionado — Receber pelo Arah (2026-12-04)

- Quem vende, hospeda ou organiza compra coletiva cadastra para onde vai o dinheiro: nome do titular, CPF ou CNPJ e uma chave Pix (CPF, CNPJ, e-mail, celular ou aleatória).
- O app e a API conferem os dígitos verificadores e o formato da chave. Com a chave em branco, o app usa o próprio documento.
- **App**: tela "Receber pelo Arah" em Configurações e em Minha loja (que antes só explicava a chave Pix). Ela mostra a situação da conta: pronta para receber, em análise ou não aprovada.
- **API**:
  - `GET/PUT api/v1/users/me/receiving-account` mostra o documento mascarado e fica fora do cache do BFF;
  - o provedor é neutro (`IReceivingAccountProvider`): conta simulada fora de produção e, em produção ou com o Asaas, os dados ficam em análise até a subconta ser ligada;
  - provedor fora do ar não perde os dados.
- **Repasses**: o repasse automático vai para o id da conta no provedor. Sem conta ativa, o saldo espera, sem usar mais o id da pessoa como conta.
- **Banco**: tabela `receiving_accounts`, uma por pessoa (migração `AddReceivingAccounts`).
- Testes:
  - serviço: CPF, CNPJ e chave Pix, provedor e conta, provedor fora do ar, repasse só com conta ativa;
  - API: ida e volta;
  - app: validação e cadastro.

### Adicionado — Fotos e vídeos em pedidos, ofertas, hospedagens e compras coletivas (2026-12-04)

- Quem pede, oferece, hospeda ou organiza uma compra coletiva agora mostra fotos e um vídeo: até 10 itens, 1 vídeo de até 50 MB (limites de mídia do território). A primeira foto é a capa.
- **App**:
  - os formulários têm o campo "Fotos e vídeos": escolher fotos, um vídeo ou tirar foto, remover e tocar a estrela para usar como capa;
  - as listas mostram a capa no lugar do ícone (no cartão da hospedagem, a capa ocupa a faixa; no cartão da viagem, a capa do anúncio);
  - o detalhe mostra um carrossel, e tocar abre em tela cheia com zoom nas fotos e o vídeo tocando;
  - quem é dono troca as fotos depois pelo botão "Fotos e vídeos";
  - se as fotos não subirem, o pedido, anúncio ou compra fica salvo e a pessoa é avisada.
- **API**:
  - `PUT api/v1/media/owners/{demand|stay-listing|group-buy}/{id}` troca a lista de uma vez, e só o dono pode;
  - pedidos, hospedagens e compras trazem `media`; os pedidos de estadia trazem `listingCoverUrl`;
  - cada funcionalidade diz quem é dono das suas fotos (`IMediaOwnerResolver`), e o serviço de mídia (`EntityMediaService`) não conhece nenhuma delas;
  - vídeos `.mov` do iPhone (`video/quicktime`) passam a ser aceitos no upload.
- Sem migração: os anexos usam a tabela de mídia que já existe, com três novos tipos de dono.
- Testes: ordem e capa, só o dono troca, limites (serviço); no app, limites, envio só do que é novo, o campo, a galeria e a capa na lista de pedidos.

### Adicionado — Ofertas dos vizinhos em Demandas (2026-12-04)

- Além de pedir ("procuro"), um morador agora pode oferecer ("ofereço"): aulas, consertos, coisas para dar ou vender. Na lista, as abas Tudo, Demandas e Ofertas seguem o `DemandsScreen` do handoff, e cada oferta leva o selo "Oferta".
- Responder a uma oferta é dizer "Tenho interesse": só o recado e quando pode, sem preço. Quem ofereceu vê os interessados e escolhe com quem combinar pelo mesmo fluxo dos pedidos (escolher, recusar, concluir, conversar). Os avisos usam o texto de oferta ("Alguém tem interesse", "Você foi escolhido").
- **API**: `direction` (`Need` ou `Offer`) ao criar e como filtro da lista de abertos; a resposta traz `direction`. Só o nome exato é aceito.
- **Banco**: coluna `Direction` em `demands` (migração `AddDemandDirection`); tudo que já existe fica como pedido.
- **App**:
  - o formulário escolhe entre "Procuro" e "Ofereço", e os textos mudam conforme a escolha;
  - o botão principal virou "Pedir ou oferecer".
- Testes: lista separada e aviso de oferta (serviço); no app, os filtros e o interesse sem preço.

### Adicionado — Hospedagem: limpeza, reserva automática e check-in pelo app (2026-12-04)

- **Taxa de limpeza**: valor por estadia, somado uma vez ao total. Fica gravada no pedido, então mudar a taxa depois não altera o que já foi combinado.
- **Reserva automática** (opção da hospedagem): com as datas livres, o pedido já entra aceito e as noites ficam ocupadas. As datas são conferidas com a hospedagem travada. Quem hospeda recebe o aviso "Nova reserva confirmada", e no app o botão final vira "Reservar".
- **Instruções de chegada** (código da fechadura, Wi-Fi, chave): são privadas. Quem hospeda vê no anúncio; o hóspede vê com a estadia aceita, de 2 dias antes da entrada até a saída.
- **Check-in e check-out pelo app**:
  - o hóspede faz check-in a partir do dia da entrada, e quem hospeda é avisado;
  - depois do check-in não dá mais para cancelar;
  - o check-out pode ser marcado pelo hóspede ou por quem hospeda, e avisa a outra parte;
  - o pedido mostra "Hospedado agora" e "Concluída".
- **API**: `POST stays/requests/{id}/check-in` e `/check-out`. Os campos `cleaningFeeCents`, `instantBook` e `checkInInstructions` entram no anúncio; `cleaningFeeCents`, `checkedInAtUtc`, `checkedOutAtUtc`, `canCheckIn`, `canCheckOut` e `checkInInstructions` entram no pedido.
- **Banco**: migração `AddStayCheckIn`, com colunas novas em `stay_listings` e `stay_requests`.
- **Pagamento**: continua combinado entre as pessoas (simulado no app) até o provedor ser configurado. Com o provedor, a reserva automática vai esperar o Pix, e a limpeza vai para quem limpa.
- Testes: reserva automática com limpeza, check-in e check-out com instruções (serviço), e no app a leitura da API, o total com limpeza, o botão Reservar, as instruções e o check-in.

### Adicionado — Pagamentos reais com provedor desacoplado, Asaas primeiro (2026-12-04)

- A cobrança agora passa por uma interface neutra (`IPaymentProvider`: cobrar, consultar, estornar, ler o aviso do provedor). Trocar de provedor é escrever outra implementação e mudar `Payments:Provider`; checkout, serviços, tabelas e app não mudam. A spec é a `F07-pagamentos-asaas`, e o guia está em `docs/ops/PAGAMENTOS_PROVEDOR.md`.
- **Asaas** (`Infrastructure/Payments/Asaas`):
  - acha ou cria o cliente pelo id do usuário;
  - cria a cobrança Pix (copia e cola e QR) ou cartão (página do Asaas, sem dados de cartão no Arah), já com o split para vários recebedores;
  - consulta, estorna e traduz os status (pago, pendente, estornado, contestado).
- **Checkout do mercado**: o pagador vem do perfil (nome, e-mail, CPF); sem CPF, a resposta pede para completar o cadastro. A resposta do pagamento ganhou `paymentUrl` e `pixQrCodePngBase64`.
- **Webhook** `POST api/v1/webhooks/payments/{provider}`:
  - token errado responde 401;
  - cobrança paga confirma o checkout consultando o provedor, sem pagar duas vezes;
  - referência desconhecida é confirmada e registrada no log;
  - provedor fora do ar responde 503, para o aviso ser reenviado.
- **Configuração**: `Payments__Provider=asaas`, `Payments__Asaas__ApiKey` e `Payments__Asaas__WebhookToken` como segredos do deploy. Com `asaas` e sem as chaves, a API não sobe. Sem `Payments:Provider`, nada muda.
- **Fica para depois**: cadastro de recebedores (subcontas), split por território, hospedagem com pagamento e compra coletiva com pagamento.
- Testes: conector com HTTP simulado, adaptador e webhook pela API.

### Adicionado — Hospedagem, 1ª entrega da FASE18 (2026-12-04)

- Estadias com quem é do território, como no `HostingScreen` e no `ReservaJourney` do handoff. Morador verificado anuncia uma casa inteira, um quarto privativo, uma cama em quarto compartilhado ou um camping, com preço por noite, capacidade, mínimo de noites e regras. Membros pedem a estadia, quem hospeda aprova, e o pagamento é combinado direto com essa pessoa (Pix ou dinheiro), porque a cobrança pela plataforma ainda não está ligada em produção. A spec é a `F18-hospedagem`.
- **API** (`api/v1/stays`, jornada `stays` no BFF):
  - listar as hospedagens ativas do território ou as minhas; anunciar; ver o detalhe com as datas ocupadas; editar, pausar e reativar;
  - pedir estadia (`POST {id}/requests`, com entrada, saída, pessoas e recado);
  - pedidos que fiz ou recebi (`GET requests?role=guest|host`); aceitar, recusar e cancelar.
- **Regras**:
  - quem não é membro não vê nada; pausada some da lista; quem foi bloqueado por quem hospeda não pede; quem a pessoa bloqueou some da lista dela antes de paginar;
  - o pedido respeita o mínimo de noites e a capacidade, e guarda o preço da noite; cada pessoa tem um pedido esperando por hospedagem (índice único parcial);
  - aceitar confere as datas com a hospedagem travada: duas estadias aceitas nunca ocupam a mesma noite;
  - cancelar vale para as duas partes, antes da entrada, e libera as noites.
- **Avisos**: pedido novo (para quem hospeda), aceito e recusado (para quem pediu), cancelado (para a outra parte). O pedido e o aviso são gravados na mesma transação. No app, o aviso abre a aba certa.
- **Banco**: tabelas `stay_listings` e `stay_requests`, na migração `AddStays` (gerada pelo `dotnet ef`).
- **App**: Hospedagem saiu do "Em breve" e ganhou:
  - abas Explorar, Minhas reservas e Hospedar;
  - cards com a faixa do tipo de acomodação, quem hospeda, capacidade, preço por noite e o botão Reservar;
  - reserva em três passos (quando, quantas pessoas, revisar), que começa na primeira data livre e trava datas ocupadas;
  - detalhe com regras e datas ocupadas; para quem hospeda, editar, pausar e reativar;
  - pedidos com aceitar, recusar, cancelar e conversar.
- **Fica para depois**: pagamento pela plataforma (escrow, split com limpeza e plataforma, liberação no check-in), check-in e check-out, auto-aprovação condicional, modalidades semanal e mensal, bloqueio manual de datas e avaliações.
- Testes: serviço (anunciar e validar; pedir, aceitar e datas ocupadas; cancelar; pausada e bloqueios), HTTP (401, lista vazia, 403, tipo inválido, 404) e app (leitura da API, primeira data livre, avisos, lista, visitante, reserva em três passos, aceitar e anunciar).

### Adicionado — Compra coletiva, 1ª entrega da FASE17 (2026-12-04)

- Quanto mais gente entra, menor o preço, como no `GroupBuyScreen` do handoff. Quem organiza abre a compra com meta, faixas de preço por quantidade e prazo. Os membros do território entram com a quantidade que querem. O pagamento é combinado em reais com quem organiza, então a fase não depende da moeda territorial (F22), que entra depois como opção. A spec é a `F17-compra-coletiva`.
- **API** (`api/v1/group-buys`):
  - listar as compras abertas do território (as que fecham antes vêm primeiro) ou as minhas, ou seja, as que organizei ou em que entrei;
  - abrir uma compra, o que só morador verificado pode fazer: prazo entre 1 hora e 180 dias e de 1 a 5 faixas cujo preço não sobe;
  - ver o detalhe, com total, faixa alcançada, próxima faixa e a minha quantidade;
  - entrar ou mudar a quantidade (`PUT .../participation`) e sair (`DELETE`);
  - fechar e cancelar, o que só quem organizou pode fazer.
- **Regras**:
  - quem não é membro do território não vê as compras dele;
  - só quem organizou vê quem entrou e com quanto;
  - quem foi bloqueado por quem organiza não entra;
  - entrar e sair só valem com a compra aberta e dentro do prazo, e o banco confere isso no mesmo comando;
  - fechar e cancelar são atômicos.
- **Avisos**: a meta foi alcançada (para quem organizou); a compra foi fechada, com o preço da faixa (para quem entrou); a compra foi cancelada. No app, tocar no aviso abre a compra.
- **Banco**: tabelas `group_buys` e `group_buy_participants`, na migração `AddGroupBuys`. Ela foi escrita à mão no padrão do EF, porque o `dotnet ef` do PC foi bloqueado pelo Smart App Control.
- **App**: Compra coletiva saiu do "Em breve" e ganhou:
  - lista com as abas Abertas e Minhas;
  - detalhe com progresso, avatares de quem entrou, faixas lado a lado com a alcançada em destaque, economia por unidade e quanto falta para a próxima faixa;
  - seletor de quantidade com os botões entrar, mudar e sair;
  - para quem organizou: lista de quem entrou com o botão de mensagem, e as ações fechar e cancelar, ambas com confirmação;
  - formulário de abertura, com meta, unidade, prazo e até 3 faixas validadas.
- **Fica para depois**: catálogo de produtores, agenda recorrente, votação de produtos, entregas e moeda territorial (opcional).
- Testes:
  - serviço: quem organiza e validação; quem não é membro; soma, faixas e aviso da meta; lista de quem entrou; fechar; sair, cancelar, prazo e bloqueio;
  - HTTP: 401, lista vazia, 403 e 404;
  - app: leitura da API e economia, faixas digitadas, aviso que abre a compra, lista para morador e para visitante, entrar com quantidade e fechar a compra.

### Adicionado — Demandas e ofertas, 1ª entrega da FASE19 (2026-12-04)

- O morador pede ao território o que precisa, uma coisa ou um serviço. Os vizinhos respondem com ofertas, quem pediu escolhe uma e as duas pessoas combinam os detalhes por mensagem direta. A spec é a `F19-demandas-ofertas`.
- **API** (`api/v1/demands`):
  - listar os pedidos abertos do território ou os meus, em páginas com `hasMore`;
  - abrir um pedido, o que só morador verificado pode fazer;
  - ver o detalhe;
  - oferecer: quem oferece precisa ser membro do território, não pode ser quem pediu e só pode ter uma oferta em aberto por pedido;
  - escolher, recusar e desistir de ofertas, e cancelar ou concluir o pedido.
- **Regras**:
  - pedidos são do território: quem não é membro não vê nenhum, nem os públicos;
  - pedido "só para moradores" não aparece para quem não mora no território;
  - quem pediu e bloqueou alguém não recebe oferta dessa pessoa, e as ofertas antigas dela somem;
  - toda troca de estado é atômica no banco, com UPDATE condicional e um índice único parcial que garante uma oferta em aberto por pessoa. Em duas ações ao mesmo tempo, uma perde com 409;
  - pedido de quem a pessoa bloqueou não aparece;
  - cada oferta só é vista por quem pediu e por quem ofereceu;
  - escolher uma oferta recusa as outras que estavam em aberto;
  - cancelar o pedido recusa as ofertas em aberto.
- **Avisos**: chegou oferta; a oferta foi escolhida; a oferta não foi escolhida; o pedido foi cancelado. No app, tocar no aviso abre o pedido.
- **Banco**: tabelas `demands` e `demand_offers`, criadas pela migração `AddDemands`.
- **BFF**: jornada `demands`, fora do cache.
- **App**: Demandas saiu do "Em breve" no hub Serviços e ganhou:
  - lista com as abas Abertos e Meus pedidos;
  - formulário de pedido, com tipo, título, detalhes, categoria, orçamento e a opção "só moradores";
  - detalhe com as ofertas, o formulário de oferta e o botão Conversar.
- **Fica para depois**: pagamento com escrow e repasse, negociação dentro da oferta, imagens e filtros por categoria, preço e prazo.
- Testes:
  - serviço: quem pode pedir; quem vê; regras da oferta; quem vê cada oferta; escolher, concluir, desistir, recusar e cancelar; validação do domínio;
  - HTTP: 401, lista vazia, 403 para quem não mora, tipo inválido e 404;
  - app: leitura da API, valor em centavos, aviso que abre o pedido, lista para morador e para visitante, escolha da oferta e envio de oferta.

### Adicionado — Eleições com candidatos (2026-12-04)

- Nova votação do tipo **Eleição**. Cada opção da cédula é um candidato morador, com uma proposta de até 140 caracteres, como no `ElectionsScreen` do handoff.
- **API** (`POST api/v1/territories/{id}/votings`):
  - aceita `type: "Election"` com `candidates: [{name, userId, pitch}]`, e as opções passam a ser os nomes dos candidatos;
  - só curador abre eleição;
  - cada candidato precisa morar no território, e são de 2 a 10 pessoas diferentes, com nomes diferentes;
  - em outros tipos de votação, mandar candidatos é recusado;
  - a resposta traz `candidates` com nome, pessoa e proposta.
- **Banco**: coluna `CandidatesJson` em `votings` (migração `AddVotingCandidates`, nula fora de eleições).
- **App**:
  - ao criar a votação, o tipo Eleição troca a lista de opções por candidatos;
  - "Adicionar candidato" busca moradores do território pelo nome, e cada candidato tem o campo de proposta;
  - no card, cada candidato aparece com avatar de morador e a proposta embaixo do nome.
- Testes:
  - serviço: curador cria com moradores; visitante, candidato único e nome repetido são recusados; morador sem curadoria não abre eleição; outro tipo com candidatos é recusado; candidato fora das opções;
  - app: leitura dos candidatos, card com a proposta e criação da eleição com busca só de moradores.

### Adicionado — Caixa de entrada de DMs em páginas (2026-12-04)

- **API** (`GET api/v1/chat/direct`):
  - aceita `pageNumber` e `pageSize` (padrão 50, máximo 100), da conversa mais recente para a mais antiga;
  - a resposta diz em `hasMore` se há próxima página e em `hasUnreadLater` se há conversa não lida nas páginas seguintes, para o ponto da barra de cima não depender de carregar tudo;
  - conversas com quem a pessoa bloqueou não aparecem nem contam como não lidas;
  - nome e "não lida" só são calculados para as conversas da página.
- **App**:
  - a caixa de entrada vem em páginas de 30, com "Carregar mais" no fim;
  - atualizar (ou voltar de uma conversa) recarrega as páginas já abertas, então a lista não encolhe;
  - o ponto de não lida também acende com DM não lida mais abaixo.
- Testes:
  - serviço: páginas em ordem, não lida nas páginas seguintes e conversa com bloqueado;
  - app: "Carregar mais", recarga das páginas abertas, ponto de não lida e leitura da página.

### Adicionado — Salvos no servidor (2026-12-04)

- Os posts salvos pelo marcador do card ficam na conta e aparecem iguais em qualquer aparelho. Antes ficavam só no aparelho.
- **API** (`api/v1/users/me/saved-posts`):
  - `GET` lista os salvos, mais recentes primeiro, com título e autor, e diz em `hasMore` se há próxima página.
  - Vale a regra do feed: só entra e só aparece o post publicado que a pessoa pode ver. Isso deixa de fora post só para moradores de território onde ela não mora (ou deixou de morar) e post de autor que ela bloqueou. O que fica de fora não ocupa lugar na página.
  - Guardar post que a pessoa não pode ver responde 404, como post inexistente.
  - `PUT {postId}` guarda sem duplicar; responde 404 se o post não existe.
  - `DELETE {postId}` tira dos salvos.
- **Postgres**: guardar usa `INSERT … ON CONFLICT DO NOTHING` e tirar apaga direto. Assim, dois pedidos iguais ao mesmo tempo não dão erro.
- **Banco**: tabela `saved_posts`, com chave `(UserId, PostId)`, índice por `(UserId, SavedAtUtc)` e FK para `users` em cascata. A migração `AddSavedPosts` foi gerada com `dotnet ef`.
- **BFF**: `me/saved-posts` fica fora do cache.
- **App**:
  - Salvos abre com a cópia local e depois acerta com o servidor;
  - busca todas as páginas;
  - o que estava salvo só no aparelho sobe uma vez por conta. Depois disso o servidor manda, e o que foi tirado em outro aparelho não volta;
  - se a subida falhar sem rede, o post fica no aparelho e sobe na próxima vez;
  - marcar e desmarcar vai para o servidor; se ele recusar, só aquela marcação é desfeita.
- Testes:
  - HTTP: 401, guardar e listar com título e autor, guardar de novo sem duplicar, tirar e post inexistente (404);
  - serviço: post só para moradores, autor bloqueado, oculto que não ocupa a página e página enorme;
  - app: sincronização, migração única, falha de rede na migração, volta atrás só da marcação que falhou e carga cruzada com marcação (nada sobe duas vezes).

### Segurança — Comprovante do pedido para morar fica privado (2026-12-04)

- Antes, a foto opcional do pedido de residência subia como mídia pública: quem tivesse o link via o comprovante de endereço.
- Agora vai para `POST /api/v1/memberships/{territoryId}/residency-request/document`:
  - o arquivo é guardado como evidência privada (`DocumentEvidence`, tipo Residency) e só a curadoria do território baixa;
  - vale para quem ainda é visitante, porque o envio privado que já existia exigia ser morador;
  - o id volta e vai na mensagem do pedido como `[comprovante: evidence:<id>]`.
- Em "Pedidos para morar", a marca sai do texto e aparece **Ver comprovante**:
  - o arquivo é baixado na hora pelo download de evidências da curadoria e não fica salvo no aparelho;
  - quem não é da curadoria recebe 403 e um aviso.
- Testes:
  - HTTP: 401 sem token, 400 para tipo não aceito, e 200 para visitante, com só a curadoria baixando (quem enviou recebe 403);
  - app: a marca na mensagem e abrir o comprovante.
- O download de evidências da curadoria responde **403** (antes 401) para quem está logado mas não é curador nem moderador. O 401 fazia o app achar que a sessão tinha caído.

### Adicionado — Loja responde perguntas sobre produtos (2026-12-04)

- **API**: `POST /api/v1/inquiries/{id}/reply` (body `message`, até 1000 caracteres).
  - Só o dono da loja do item responde: 403 para os outros, 404 para pergunta que não existe, 400 para resposta vazia ou longa demais.
  - Dá para corrigir a resposta depois, e responder não fecha a pergunta.
  - `InquiryResponse` ganhou `replyMessage` e `repliedAtUtc`, em `inquiries/me` e `inquiries/received`.
- **Banco**: colunas `ReplyMessage` e `RepliedAtUtc` em `item_inquiries`. A migração `AddInquiryReply` foi gerada com `dotnet ef`.
- **App**:
  - em "Minha loja", cada pergunta recebida abre "Responder pergunta" e as respondidas aparecem como "Respondida";
  - no produto, "Suas perguntas" mostra o que você perguntou e a resposta da loja, ou "Esperando a resposta da loja".
- Testes:
  - `InquiryReplyTests`: dono responde e corrige, outra pessoa é recusada, vazio, longo e inexistente;
  - app: responder e ver a resposta.

### Adicionado — Pedidos para morar: aprovar e recusar no app (2026-12-04)

- Até aqui, o pedido de residência saía do app para a curadoria (ou para as pessoas indicadas), mas ninguém tinha onde responder.
- Nova tela "Pedidos para morar" (`/residency-requests`). Cada pedido mostra:
  - quem pediu, com toque para o perfil;
  - a mensagem;
  - há quanto tempo foi feito.
- Respostas:
  - **Aprovar** torna a pessoa moradora;
  - **Recusar** pede confirmação.
  - Um pedido que já não é seu (403) avisa e continua na lista.
- O atalho fica sempre na Gestão, e no Perfil quando há pedidos ("N esperando resposta"). A lista se atualiza a cada 2 minutos e ao puxar a Gestão para baixo.
- Cada pedido mostra para qual território é ("para morar em…").
- Pedido que outra pessoa já respondeu: a API devolve 200 com o status antigo, e o app confere o status, avisa e tira o pedido da lista.
- BFF: jornada `join-requests` → `api/v1/join-requests` (`incoming/paged`, `{id}/approve`, `{id}/reject`), fora do cache.
- Testes: `residency_requests_screen_test.dart`, o atalho no `profile_screen_test.dart`, e a rota e o cache no BFF.

### Adicionado — Cupom na assinatura (2026-12-04)

- Em "Apoiar o território", "Tenho um cupom" abre o campo do código.
- **Aplicar** valida o cupom na API (`coupons/{code}`) e mostra o desconto, percentual ou em reais, e quanto a pessoa paga no plano escolhido.
- Quando o cupom não existe, ou venceu ou esgotou, o erro aparece no próprio campo.
- O código vai junto ao assinar (`couponCode` em `POST subscriptions`).
- O gateway do Mercado Pago ainda não aplica desconto, então recusa a assinatura com cupom. Assim ninguém é cobrado pelo preço cheio depois de ver o desconto.
- Correção: `SubscriptionGatewayFactory` escolhe o gateway pelo nome. Com os dois registrados, o padrão (Stripe) caía no último registrado, que é o Mercado Pago.
- BFF: jornada `coupons` → `api/v1/coupons`, fora do cache.
- App: `subscriptionsRepositoryProvider`, para os testes trocarem o repositório.
- Testes: cálculo do desconto, cupom válido indo na assinatura e cupom inexistente.

### Adicionado — Métricas do território (2026-12-04)

- "Métricas" em Serviços deixou de ser "Em breve". A tela segue o `MetricsScreen` do UI kit e mostra os últimos 30 dias:
  - membros (total de moradores);
  - novos membros;
  - posts;
  - eventos;
  - vendas do mercado, em quantidade e valor.
- A API ainda não tem atividade por dia, então o gráfico semanal do handoff fica para quando ela tiver.
- API: "novos membros" deixou de ser um 0 fixo (TODO). Agora conta quem entrou no território nos últimos 30 dias, via `ITerritoryMembershipRepository.CountJoinedAsync` (InMemory e Postgres).
- O app manda `toUtc` (agora), para eventos marcados no futuro não entrarem na conta.
- BFF: jornada `analytics` → `api/v1/analytics` (`territories/{id}/stats?fromUtc=`), fora do cache.
- Testes: `metrics_screen_test.dart`, além da rota e do cache no BFF.

### Adicionado — Perfil de outra pessoa no app (2026-12-04)

- Nova tela `/people/:userId`, que mostra:
  - foto, nome, bio e "No Arah desde";
  - posts, eventos (criados e frequentados) e lugares confirmados;
  - interesses.
- Ações na tela:
  - "Mensagem" abre a conversa direta;
  - "Conectar" pede conexão; quando já existe ligação, o botão mostra "Pedido enviado", "Responder pedido" ou "Conectados";
  - ⋯ abre denunciar e bloquear.
- Quem foi bloqueado aparece sem botões de contato.
- Perfil privado para quem vê (403) mostra uma explicação em vez de erro.
- Como chegar ao perfil:
  - pelo avatar ou nome de quem postou, no feed e no detalhe do post;
  - por quem comentou;
  - pela lista de quem vai a um evento;
  - por "Ver perfil de…" no menu ⋯ de post e comentário.
- BFF: jornada `people` → `api/v1/users` (`{userId}/profile` e `{userId}/profile/stats`), fora do cache, porque o que aparece depende de quem vê.
- Testes: `person_profile_screen_test.dart`, além da rota e do cache no BFF.

### Corrigido — Conversas no app (2026-12-03)

- O ponto de mensagem não lida na barra do topo:
  - conta canais e grupos desde a primeira carga, mesmo com a aba "Conversas" aberta;
  - ignora DMs de quem foi bloqueado e se atualiza ao bloquear ou desbloquear.
- A caixa de entrada atualiza prévia, hora e não lidas quando a pessoa volta de uma conversa ou envia mensagem.
- Ao voltar para as conversas, a aba marcada é a mesma que estava aberta.

### Adicionado — Mapa colaborativo no app (2026-12-03)

- Botão "Sugerir lugar" no mapa:
  - entra em modo de escolha, com um aviso para tocar onde fica o lugar;
  - abre uma folha com nome e categoria. As categorias são as aceitas pela API (estabelecimento, órgão do governo, espaço público, espaço natural), com rótulos no idioma do app;
  - envia para `POST map/entities`.
- O lugar sugerido aparece no mapa na hora, como sugerido, sem esperar a próxima carga dos pins. Com o filtro de corpos d'água ligado, ele não aparece.
- Lugar sugerido ganha "Confirmar que existe" na folha do pin (`POST map/entities/{id}/confirmations`). Quem não é morador recebe a mensagem de que só moradores confirmam.
- Testes: `test/features/map/presentation/suggest_place_test.dart`.

### Adicionado — Mensagens diretas (DM) (2026-12-03)

- API:
  - `POST /api/v1/chat/direct` abre a conversa direta com alguém do território, ou devolve a que já existe;
  - `GET /api/v1/chat/direct?territoryId=` é a caixa de entrada: com quem, a última mensagem e se há não lidas.
- Regras da DM:
  - exige a flag `ChatDmEnabled`;
  - os dois precisam ser membros do território e sem bloqueio entre eles;
  - uma conversa nova respeita o `contactVisibility` de quem recebe (padrão: só de morador);
  - enviar mensagem é recusado se houver bloqueio.
  - a conversa de um par é única por território: o Id é derivado do par, e duas aberturas simultâneas não criam duas conversas;
  - "não lida" é ter mensagem da outra pessoa depois do lido; responder sem ler não esconde a mensagem nova;
  - marcar como lida usa a mensagem confirmada como limite, então o que chegou depois continua não lido.
- App: abrir a conversa marca a mensagem mais nova como lida e atualiza a caixa de entrada e o selo do topo.
- Domínio: a DM passou a ser do território. Antes o domínio exigia DM sem território, mas o acesso exigia território, e por isso nenhuma DM podia existir.
- BFF:
  - caixa de entrada e mensagens das conversas saíram do cache, para a mensagem nova aparecer na hora;
  - rotas documentadas na jornada `chat`.
- App, como o `ChatListScreen` do UI kit:
  - nova aba **Conversas**, que abre primeiro, com avatar, nome, hora, última mensagem ("Você: …" quando é minha) e o ponto de não lida;
  - "Mandar mensagem para {nome}" no ⋯ de posts e comentários;
  - o ponto de Mensagens da top bar conta as DMs.
- Testes:
  - serviço: abrir uma vez e reaproveitar, caixa de entrada com não lidas, flag desligada, para si mesmo, bloqueio, quem recebe;
  - caixa de entrada no app;
  - cache do BFF.

### Adicionado — Minha loja: vendas e perguntas recebidas (2026-12-03)

- App, aba "Minha loja":
  - **Vendas**: as mais recentes, com valor líquido e situação (aguardando liberação, pronta para repasse, repassada…). Vêm de `seller-balance/me/transactions`.
  - **Perguntas recebidas**: com o nome do produto e a mensagem. Vêm de `inquiries/received`.
- BFF: o saldo e as vendas da minha loja saíram do cache.
- Testes: leitura dos dados da API; listas com valores e nomes; estados vazios; cache do BFF.

### Adicionado — Detalhe do produto: avaliações e perguntar ao vendedor (2026-12-03)

- App: tocar num produto do Mercado abre o detalhe.
  - Mostra capa, preço, loja, descrição e o botão de pôr na sacola.
  - Mostra a média e as avaliações, com a resposta da loja quando houver.
  - "Avaliar": 1 a 5 estrelas e comentário. Avaliar de novo troca a avaliação anterior.
  - "Perguntar ao vendedor": a pergunta vai para a loja. Se a loja libera o contato, ele aparece na hora.
- BFF: avaliações (`…/ratings`, `…/ratings/average`) e perguntas (`inquiries/*`) saíram do cache, para a avaliação aparecer logo depois de enviada. As rotas foram documentadas na jornada `marketplace-v1`.
- A capa do produto virou componente (`ProductCover`), usado na grade e no detalhe.
- Testes:
  - média e contato da loja;
  - detalhe com avaliações e resposta;
  - avaliar só com estrelas escolhidas;
  - pergunta com o contato liberado;
  - cache do BFF.

### Adicionado — Verificação de residência por localização e por comprovante (2026-12-03)

- App: "Sua participação" refeita com o design system.
  - Mostra o papel e o estado da verificação: não verificada, ou verificada pela localização ou por comprovante, com a data.
  - Morador ainda não verificado vê duas formas de verificar:
    - **pela localização**: pega a posição de agora e chama `verify-residency/geo`;
    - **por comprovante**: envia o arquivo para `verify-residency/document/upload`. O arquivo fica privado e abre uma verificação para a curadoria.
  - Visitante vê só "Solicitar residência". Antes aparecia também "verificar por localização", que sempre falhava porque a API exige ser morador.
- BFF: o envio do comprovante foi documentado no registry da jornada `membership`.
- `imageMimeType` foi para `core/utils/image_mime.dart` e é usado pela foto do perfil e pelo comprovante.
- Testes: flags e datas da verificação; o que visitante, morador e morador verificado veem.

### Adicionado — Detalhe do evento: participação, quem vai e cancelar (2026-12-03)

- API:
  - `DELETE /api/v1/events/{id}/participation` para desistir de um evento (tira o interesse ou a presença). É idempotente;
  - o evento da jornada passa a trazer `createdByUserId`, para o app saber quem pode cancelar.
- BFF: jornada `events-v1` (→ `api/v1/events`) com participantes, desistir e cancelar, fora do cache.
- App:
  - tocar num evento abre o detalhe: data e hora, lugar, quem organiza e a descrição inteira;
  - no detalhe: "Tenho interesse", "Confirmar presença", "Desistir" e quem vai (confirmados primeiro);
  - quem criou pode "Cancelar evento", com confirmação;
  - as contagens mudam na hora; eventos cancelados aparecem marcados na lista.
- Testes:
  - serviço (desistir só tira a própria participação, de forma idempotente);
  - contagens;
  - detalhe (confirmar, desistir, quem vai, cancelar só para quem criou).

### Adicionado — Privacidade das conexões (2026-12-03)

- App: "Privacidade das conexões" em Configurações (`GET/PUT connections/privacy`). Cada escolha grava na hora e volta se a API recusar.
  - Quem pode me adicionar: qualquer pessoa, só moradores, só quem eu adicionei, ninguém.
  - Quem vê minhas conexões: só eu, minhas conexões, quem é do território, todo mundo.
  - Mostrar conexões no perfil.
- BFF: a lista de conexões, os pendentes e a privacidade saíram do cache, para aceitar ou remover aparecer na hora. Busca e sugestões continuam em cache.
- Testes: tela (grava na hora, desfaz na recusa), nomes da API, BFF.

### Adicionado — Configurações: editar perfil com foto e idioma do app (2026-12-03)

- "Editar perfil" em Configurações e no Perfil, numa folha só:
  - trocar a foto (galeria → `media/upload` → `PUT me/profile/avatar`), nome e bio;
  - salva só o que mudou.
- "Idioma" em Preferências (Português / English):
  - guardado no aparelho;
  - o app inteiro troca na hora (antes o português era fixo).
- BFF: `me/profile`, `me/preferences` e `me/interests` nunca saem do cache. Antes, depois de editar, o app podia mostrar o perfil antigo por até 90 s.
- Testes:
  - troca de idioma e o que fica guardado;
  - folha de edição (salva só o que mudou);
  - BFF (dados editáveis fora do cache).

### Adicionado — Notificações: marcar todas, hora relativa e abrir o assunto (2026-12-03)

- API:
  - `POST /api/v1/notifications/read-all` e `GET /api/v1/notifications/unread-count`.
  - Marcar uma notificação como lida agora grava de fato em Postgres. Faltava o commit da unidade de trabalho, então a leitura se perdia.
- BFF:
  - a jornada `notifications` nunca sai do cache, para lida/não lida aparecer na hora;
  - `read-all` e `unread-count` documentados.
- App, como a tela de notificações do UI kit:
  - "marcar todas como lidas" (`done_all`) no cabeçalho quando há não lidas;
  - hora relativa ("5min", "3h");
  - ícone e cor pela família do tipo (`post.created`, `event.created`…);
  - tocar marca como lida e abre o assunto: post (com território), eventos, conexões, alertas, curadoria, assinaturas, termos.
- `relativeTimeLabel` foi para `core/utils/relative_time.dart`; o feed reexporta.
- Testes: repositório em memória (marcar todas, contagem), BFF (sem cache) e tela (hora, marcar todas, abrir post).

### Adicionado — Termos, LGPD, denúncia e bloqueio no app (2026-12-03)

- API: `GET /api/v1/terms/pending` e `GET /api/v1/privacy/pending`.
  - Listam o que o usuário ainda não aceitou: o exigido pelo papel dele mais a versão vigente que vale para todos.
  - O `required` existente lista o exigido mesmo depois de aceito, então não serve para o aceite no app.
- BFF: jornadas `terms`, `privacy`, `reports` e `blocks` (api/v1); `me/export` e `DELETE me` documentados na jornada `me`.
  - `pending`, `required`, aceites e `me/export` nunca saem do cache: mudam logo após uma ação do usuário ou trazem dados pessoais completos.
- Gate `register-bff-journey-check`: aceita os testes em `backend/Tests/Arah.Tests.Bff/`, onde eles vivem hoje.
- App — termos e privacidade:
  - aceite antes de entrar no app quando houver documento pendente; cada documento pode ser lido por inteiro;
  - sem rede, o app segue e pergunta de novo na próxima abertura;
  - "Termos de uso" e "Política de privacidade" para leitura em Configurações.
- App — LGPD em Configurações:
  - "Exportar meus dados" mostra o tamanho e as seções e copia o JSON;
  - "Excluir conta" pede para digitar a palavra de confirmação e depois sai da conta.
- App — segurança:
  - "⋯" nos posts de outras pessoas (feed e detalhe) e nos comentários: denunciar post, denunciar a pessoa (motivo + detalhes) e bloquear;
  - quem foi bloqueado some na hora do feed e dos comentários;
  - "Contas bloqueadas" em Configurações, com desbloquear.
- Testes:
  - repositórios, aceite, exclusão de conta, denúncia, bloqueio e Configurações;
  - mock e2e de termos, privacidade, exportação e denúncias.

### Alterado — Assinaturas no estilo do handoff; datas dos eventos no idioma (2026-12-03)

- Assinaturas como o `SubscriptionsScreen` do UI kit:
  - texto de apoio e a assinatura atual com o nome do plano;
  - planos em cards para escolher, com preço em reais e destaque no escolhido;
  - "Apoiar o território" assina o plano escolhido ("Plano atual" quando é o mesmo).
- Eventos: dia, mês e dia da semana no idioma do app ("DEZ", "qui"), com teste de widget; plano escolhido só vale enquanto estiver na lista (revisão do PR).
- e2e: busca do Mercado, eventos e assinaturas no mock do BFF, para as capturas terem conteúdo.

### Alterado — Mercado no estilo do handoff (2026-12-03)

- Mercado como o `MarketScreen` do UI kit:
  - seletor em blocos (Buscar / Minha loja) no lugar das abas;
  - busca e um aviso da economia local;
  - produtos em grade de dois, com capa (foto ou gradiente com ícone), título, loja com avatar, preço em verde e o botão de pôr na sacola;
  - "Finalizar" fixo embaixo quando há itens na sacola.
- Teste de widget da tela.

### Corrigido — Valores em reais no formato do idioma (2026-12-03)

- Preços e saldos saem como "R$ 18,00" em português e "R$18.00" em inglês, no lugar de "BRL 18.00".
- Os valores vêm de `formatMoney` (`lib/core/utils/money.dart`, com `NumberFormat.simpleCurrency`), usado em Mercado, Minha loja, checkout PIX e Assinaturas.
- `SellerBalance.formatCents` e `StoreProduct.priceLabelFor` recebem o idioma.

### Alterado — Gestão do território no estilo do handoff (2026-12-03)

- Moderação vira a Gestão do `ManageScreen` do UI kit:
  - "Você é curador de <território>" e números (moradores, na curadoria, decididos);
  - fila de curadoria com filtros em chips e cards com ícone do tipo, Aprovar e Recusar;
  - "Fila de curadoria zerada" quando vazia;
  - atalho "Abrir nova votação".
- Teste de widget da tela; tabela de fidelidade de `ANALISE_DESIGN_VS_APP_FLUTTER.md` atualizada com as ondas de UX.
- e2e: fila de curadoria no mock do BFF para as capturas.
- Revisão do PR: item em `REQUIRESHUMANREVIEW` conta como aguardando decisão (e pode ser aprovado/recusado); Casos e Evidências trazem também esses itens; os números do topo vêm de todos os itens do território, não da aba; status concluído/cancelado/automático com rótulo.

### Alterado — Minha loja no estilo do handoff (2026-12-03)

- Sem loja: convite do `StoreScreen` do UI kit (ícone, "Abra sua loja", três benefícios) e o formulário com "Abrir minha loja"
- Com loja: cabeçalho com o selo verde, nome, "Loja ativa em <território>" e saldo (pronto para saque e pendente) em `ArahStatCard`; Pagamentos em grupo (aceitar pagamentos, chave PIX, já pago); produtos em `ArahListItem` com miniatura; dados da loja no fim
- Aba extraída para `my_store_tab.dart`, com teste de widget
- e2e: loja, produtos e saldo no mock do BFF para as capturas

### Alterado — Governança no estilo do handoff (2026-12-03)

- Votações como o `ElectionsScreen` do UI kit:
  - card com título, descrição, selo Aberta/Encerrada, prazo e total de votos;
  - opções para escolher, com o botão "Confirmar voto";
  - depois de votar ou ao encerrar, a porcentagem de cada opção aparece na própria opção, com a vencedora marcada;
  - sai a folha de resultados.
- Visitante vê o aviso de que só moradores votam nas votações de moradores, e as opções ficam só para leitura.
- Revisão do PR: "Ver resultados" continua disponível na votação aberta (quem votou em outra sessão vê o andamento); falha ao buscar o resultado mostra erro e "Tentar de novo", e puxar para atualizar recarrega os resultados; a opção expõe a ação de toque para leitores de tela.
- Troféu só em votação encerrada (não cancelada) e sem empate, com "vencedora" para leitores de tela; votação só de moradores fica só para leitura até o vínculo carregar.
- Design system: `ArahPollOption` (galeria "Votação") e tipos `pollOption` e `pollPercent` nos tokens.
- e2e: o mock do BFF responde votações e resultados para as capturas

### Alterado — Mapa escuro no estilo do handoff (2026-12-03)

- Mapa interativo com o mesmo filtro escuro, vinheta e fundo do `MapCanvas` do handoff (no tema escuro), contorno do território em verde, ponto do usuário com halo e pins em gota com ícone
- Botão de localizar em vidro, filtros em `ArahChip`, legenda do território com contagem de pontos e detalhe do pin com ícone colorido
- Revisão do PR: o botão de localizar recebe foco e Enter/Espaço; o toque escolhe o pin pelo centro da gota (desenhada acima do ponto); falha ao carregar os pins aparece como "Pontos indisponíveis", não "0 pontos"; espaçamentos pelos tokens
- Design system: `ArahMapStyle.darken`, `ArahMapVignette`, `ArahMapUserDot`, `ArahMapPinMarker`, `ArahMapGlass` e `ArahMapControl`, usados também pelo `ArahMapCanvas`
- `check_material_symbols.py` também lê os `return 'nome'` de funções `...Symbol(...)` (como `mapPinSymbol`)
- e2e: o mock do BFF responde pins do mapa e o detalhe do território, e a sessão de teste usa um token com `sub` (o chat reconhece as próprias mensagens)

### Adicionado — Conversa no detalhe do post, chat, Salvos e Configurações (UX onda 3) (2026-12-03)

- Detalhe do post como no UI kit: card do post, "N comentários" e a conversa na própria tela, com campo de comentar fixo embaixo; o botão de comentar do feed abre o detalhe (sai o `FeedCommentsSheet`)
- Chat: balões com o gradiente verde (minhas mensagens) e do card (dos outros), hora no balão, estado vazio e o mesmo campo de escrita
- Salvos (`/saved`): o marcador do card do post guarda o post no aparelho (`shared_preferences`, ainda sem endpoint no BFF); abas Posts e Mercado; atalho no Perfil e nas Configurações
- Configurações (`/settings`): grupos Conta (território, interesses, salvos) e Preferências (notificações, aparência claro/escuro/sistema) e sair; o atalho do Perfil abre a tela em vez do menu
- Design system: `ArahComposer`, `ArahCommentRow`, `ArahMessageBubble`, `ArahSettingsGroup` e `ArahSettingsRow` (`arah_conversation.dart`), tipos `commentName` e `bubble` nos tokens e seção "Conversa" na galeria
- Feed: leitura do item num lugar só (`FeedItemView`) e card montado por `FeedItemCard`, usado no feed e no detalhe
- e2e: o mock do BFF responde comentários do post e mensagens do chat, para as capturas da auditoria terem conteúdo
- Chat e Salvos: numa sessão restaurada só pelo token, o usuário vem do `sub` do JWT (`currentUserIdProvider`); os salvos ficam separados por conta no aparelho (revisão do PR)
- Harness: `tool/check_material_symbols.py` (ícone fora do subconjunto falha o CI antes dos testes), `scripts/agents/design_gate_check.py` (design-gate em Python, com testes, rodando também no Agents Gates) e spec `app-ux-handoff` para as ondas de UX

### Alterado — Login, onboarding e feed só com tokens do design system (2026-12-03)

- Os estilos medidos no alinhamento pixel a pixel viraram tipos nomeados em `design-system/tokens/app.tokens.json` (`itemTitle`, `small`, `pill`, `postTitle`, `postBody`, `action`, `name`, `cardTitle`, `hero`, `navLabel`, `login*`, `buttonLg`), com os mesmos valores; `HandoffColors` passa a ler cores geradas (mapa, avatar, foto, barra inferior)
- Feed, onboarding, login, MainShell, seletor de território e detalhe do post sem `hSans/hDisplay`, `TextStyle(`, `fontSize:` nem `HandoffSurface/HandoffColors`
- `design-gate`: sai a lista de exceção; todas as telas seguem a mesma regra

### Corrigido — Build Android do CD (2026-12-03)

- `cd.yml`: job Android fixa o Java 17 (`actions/setup-java`); o runner passou a usar JDK 25, que o Gradle 8.3 do template do Flutter 3.27 não suporta

### Alterado — Abas Explorar, Publicar, Serviços e Perfil no visual da proposta (UX onda 2) (2026-12-03)

- MainShell: a barra do território fica só no Feed; as outras abas têm o título da seção (`ArahAppBar` sem voltar), como no handoff
- Explorar: card do mapa (`ArahMapCanvas`), ferramentas do território em grade e troca de território na mesma lista (`TerritorySelector(embedded: true)`)
- Publicar: aviso "Publicando em", campos com rótulo, mídia por foto ou câmera (prévia também no web), tipo e visibilidade em blocos e botão "Publicar no território"
- Serviços: introdução com o território e serviços em grade com situação (No ar / Em breve) e fase do roadmap
- Perfil: avatar com iniciais e selo, papel, convite para confirmar residência (visitante), estatísticas em cards, "Minha conta" em grade, interesses em chips e sair; ferramentas do território passam para Explorar
- Acessibilidade e robustez (revisão do PR): atalhos e cards mantêm a ação de toque para leitores de tela; botões de ícone com alvo de 44px; opções e mídia com contraste no tema claro; formulário de Publicar valida todos os campos; erro da câmera vira aviso; perfil mantém os dados e as configurações quando a atualização falha; strings de permissão de câmera e fotos no build iOS (CD)
- Componentes novos no design system: `ArahSectionLabel`, `ArahBadge`, `ArahToolTile`, `ArahServiceTile`, `ArahGrid`, `ArahStatCard`, `ArahNotice`, `ArahSegmented`, `ArahMediaButton`, `ArahAvatar`; tipos `section`, `tile`, `badge`, `stat` e cores `scrimStrong/scrimSoft` nos tokens

### Adicionado — Design system do app: tokens gerados, tema, componentes e molde de página (2026-12-03)

- `design-system/tokens/app.tokens.json` passa a ser a fonte dos tokens do app (espelho do `T` do UI kit); `tool/gen_design_tokens.py` gera `lib/core/theme/arah_tokens.g.dart` (`ArahColors`, `ArahGradients`, `ArahShadows`, `ArahRadius`, `ArahSpace`, `ArahType`) e confere as cores com `colors_and_type.css`; o CI falha se o gerado estiver desatualizado
- `AppTheme` aplica os tokens a botões, campos, chips, abas, FAB, diálogos, folhas e listas do Material; `AppDesignTokens` e `HandoffSurface` passam a ler os tokens gerados
- Biblioteca única de componentes em `lib/core/design_system.dart`: `ArahCard` e `ArahButton` absorvem `HandoffCard`/`HandoffButton` (que viram apelidos com o mesmo desenho), mais `ArahChip`, `ArahIconButton`, `ArahIconTile`, `ArahListItem`, `ArahField`, `ArahEyebrow`, `ArahSectionHeader`, `ArahContextLine`, `ArahMetaRow`, `ArahDateBadge`; estados vazio/erro redesenhados
- Molde `ArahPage`/`ArahPageList`/`ArahPageMessage`; Notificações, Eventos, Alertas, Chat, Conexões e Governança migrados (cards, chips e estados do UI kit)
- Galeria `/design-system` (debug ou `DS_GALLERY=true`)
- `design-gate` recusa tipografia e superfícies escritas à mão em `lib/features` (exceção: telas do alinhamento pixel a pixel, listadas como dívida)
- Doc `docs/frontend/flutter/DESIGN_SYSTEM_APP.md`; testes `test/core/widgets/design_system_test.dart`

### Alterado — Telas secundárias no visual da proposta (onda 1 da avaliação de UX) (2026-12-03)

- `ArahScaffold`: a cor de superfície vira uma camada própria (em `BoxDecoration` a `color` era ignorada com `gradient`, e as telas fora das abas ficavam com fundo branco); no tema escuro usa o fundo do `Device` do handoff, o mesmo da MainShell
- `ArahAppBar` (novo, `lib/core/widgets/arah_app_bar.dart`): cabeçalho do `Header kind="back"` do handoff, com botão de voltar 40×40, título Sora 21/600 e ações; sem pilha de navegação volta para `/home`. Substitui o `AppBar` do Material em 16 telas
- A barra "Em: território" sai das telas secundárias e de Publicar; o território continua na top bar do Feed, como no handoff
- Textos: "Assets" vira "Recursos do território", "Membership" vira "Sua participação", "Marketplace" vira "Mercado", o chat mostra "Canal do território" em vez de `CHANNEL · ACTIVE`, o papel aparece como Visitante/Morador/Curador em vez do enum; "Em breve" aberto sem nome usa "Este serviço"
- Estados vazios com ícone e título em Recursos e Conexões
- Teste de widget `test/core/widgets/arah_scaffold_and_app_bar_test.dart`

### Alterado — Login, onboarding e MainShell/Feed no nível visual do handoff (2026-12-03)

- Ícones com a mesma fonte do UI kit: subconjunto de Material Symbols Rounded (363 KB, antes 15 MB) gerado por `frontend/arah.app/tool/gen_material_symbols.py`, com eixos FILL/wght/GRAD/opsz
- `lib/core/theme/handoff_paint.dart`: primitivas que traduzem o CSS do handoff (gradientes angulares/radiais, blur de sombra, linha inset dos cards, `line-height: normal` como o Chrome, letter-spacing 0) e `HandoffColors`; `HandoffCard`, `HandoffButton` e `ArahMapCanvas` (porta do `MapCanvas`) reutilizáveis nas próximas telas
- Onboarding, feed (cards, selos, chips, banner de visitante), top bar e barra inferior refeitos com as medidas do UI kit; acessibilidade (alvos de 44px sem mudar o desenho, ações com rótulo, chips por teclado) e textos novos no l10n pt/en
- Pixel parity no CI (Linux): login `0,70%`, onboarding `0,46%` (limite 1%); feed com limite global de 3% + limites por região, porque o resto é suavização de glifo, emoji e reamostragem da foto
- e2e: tile de mapa PNG fixo para handoff e app, Chromium sem hinting (`--font-render-hinting=none`), captura do feed só com a tela parada, medidas e imagens do handoff no log com `HANDOFF_METRICS_LOG`
- `docs/OPERACAO_BASICA.md`: Jaeger via OTLP (o exportador dedicado foi removido)
- Filtro do feed por interesses volta como chave em "Meus interesses" (recarrega a primeira página); datas antigas do feed na ordem dia/mês do idioma

### Alterado — MainShell + Feed Flutter alinhados ao handoff com smoke/e2e incremental (2026-11-07)

- `frontend/arah.app/lib/features/home/presentation/screens/main_shell_screen.dart` ganha top bar territorial premium, bottom-nav canônica e fundo dark opaco dedicado ao shell principal
- `frontend/arah.app/lib/features/feed/presentation/screens/feed_screen.dart` passa a seguir a ordem e a linguagem do handoff: filtros `Tudo / Avisos / Vizinhança`, banner de visitante com território, cards premium do feed e rodapé territorial
- `frontend/arah.app/lib/features/feed/presentation/widgets/*` e `lib/features/territories/presentation/widgets/*` alinham banner, cards de post e seletor de território ao UI kit sem trocar o app por DOM de referência
- Rodada de continuação em `cursor/mainshell-feed-09fa`: smoke Flutter passa a esperar o placeholder de semântica antes da ativação, elimina o seletor ambíguo de `Vizinhança`, corrige contrato local do gate de navegação, remove badge de chat dependente de contrato inexistente e ajusta l10n/layout do shell/feed para aproximar o handoff sem relaxar o comparador
- Testes Flutter adicionados em `test/features/home/presentation/main_shell_screen_test.dart` e `test/features/feed/presentation/feed_screen_test.dart`, cobrindo shell, filtros e responsividade mobile
- Harness Playwright ganha `main-shell-feed.smoke.spec.js` e `main-shell-feed.pixel-parity.spec.js`, com artefatos separados de handoff/implementação/diff/composite para a jornada pós-onboarding
- Situação local medida nesta continuação: smoke agregado `login + onboarding + MainShell/Feed` verde; pixel parity segue falhando separadamente em `login` (`1,03%`), `onboarding` (`18,22%`) e `MainShell/Feed` (`17,64%`), com melhora regional em `visitorBanner` (`0,5942` -> `0,1286`), `filterBar` (`0,6023` -> `0,1696`) e `firstPost` (`0,2670` -> `0,1846`), enquanto `topBar` e `bottomNav` permanecem como gargalos de maior custo

### Segurança — Processamento de imagens sem ImageSharp (2026-12-02)

- `LocalMediaProcessingService` passa a usar **SkiaSharp** (MIT) no lugar de `SixLabors.ImageSharp` 3.1.12 (GHSA-v76p-62qx-wwq2). As versões corrigidas do ImageSharp exigem licença comercial no build Release, o que derrubava `build-test`, `harness` e CodeQL
- Mesmo comportamento: redimensiona mantendo proporção, regrava em JPEG/PNG/WebP (outros formatos caem para JPEG, qualidade 85), recusa arquivos que não decodificam e tolera dados finais incompletos
- `SkiaSharp.NativeAssets.Linux.NoDependencies` evita depender de `libfontconfig` na imagem `aspnet`
- `System.Security.Cryptography.Pkcs` fixado em 8.0.2 (GHSA-846f-f764-76mx, transitivo)
- Com isso o `dep-audit-dotnet` do job `gates` volta a passar

### Alterado — Onboarding Flutter em paridade incremental com handoff + Playwright (2026-11-07)

- `frontend/arah.app/lib/features/onboarding/presentation/screens/onboarding_screen.dart` passa a usar header próprio "Entrar no território" e composição alinhada ao handoff: título, localização, mapa, territórios próximos e CTA de visitante na ordem esperada
- `frontend/arah.app/lib/features/onboarding/presentation/widgets/*` ajusta mapa compacto dark-styled, card de localização com coordenadas, cards de território mais próximos do UI kit e CTA de continuar em largura total
- Testes Flutter adicionados em `test/features/onboarding/presentation/onboarding_screen_test.dart` cobrindo estrutura, estado vazio e responsividade mobile
- Harness Playwright ganha `onboarding.smoke.spec.js` e `onboarding.pixel-parity.spec.js`, com mocks determinísticos de geolocalização/BFF/tile OSM e artefatos separados de handoff/implementação/diff/composite
- CI `flutter-playwright` e `flutter-playwright-pixel-parity` passam a executar login + onboarding no mesmo job, preservando o gate bloqueante já existente do login

### Alterado — Login Flutter em paridade com handoff mobile + gate blocking (2026-11-06)

- `frontend/arah.app/lib/features/auth/presentation/screens/login_screen.dart` agora abre com tema dark full-screen, logo PNG oficial, eyebrow `TERRITÓRIO-PRIMEIRO`, headline/copy, CTAs e footer alinhados ao handoff `design-system/ui_kits/app/screens4.jsx`
- `frontend/arah.app/assets/images/arah-logo.png` passa a bundlar o mesmo asset do UI kit; fontes `Sora` e `Geist` já empacotadas no app continuam idênticas às do design system
- O gate de pixel parity passou a capturar o build web padrão do Flutter e ganhou checks regionais explícitos para glow, logo e CTAs, tornando falhas de cor/composição mais legíveis
- Workflow `flutter-playwright-pixel-parity` deixa de usar `continue-on-error` e passa a bloquear regressões visuais do login no CI

### Adicionado — Harness Playwright smoke para login do app Flutter (2026-11-05)

- Projeto `frontend/arah.app/e2e` com Playwright configurado para validar o build web do app
- Smoke `login.smoke.spec.js` verifica `Arah`, `Entrar com Google` e `Entrar com e-mail` em viewport mobile (`390x844`, `isMobile`, `hasTouch`, DPR 2)
- Teste `login.pixel-parity.spec.js` renderiza o handoff `design-system/ui_kits/app` como source of truth, compara a implementação Flutter pixel a pixel (`maxDiffPixelRatio <= 0.01`) e publica diff/composite nos artefatos
- Workflows `flutter-playwright` (smoke verde) e `flutter-playwright-pixel-parity` (non-blocking, falha explícita até a PR2) no CI, com upload de `playwright-report`/`test-results`
- `LoginScreen` ganhou etapa inicial com CTAs Google/e-mail alinhada ao UI kit, preservando o fluxo email-first por trás

### Adicionado — Spec draft para paridade do app com model UI via e2e (2026-11-05)

- Spec [`playwright-e2e-mock-bff.spec.yaml`](specs/features/playwright-e2e-mock-bff.spec.yaml) (`Spec-Id: playwright-e2e-mock-bff`)
- Alvo explícito: `frontend/arah.app` em paridade pixel-to-pixel com `design-system/ui_kits/app/`
- Jornadas e asserts ancorados em `design-system/handoff/Especificacao-Arah.html`
- Gate futuro de browser e2e com backend documentado (real ou mock opcional) e com artefatos de falha previstos
- Índice de specs atualizado; PR permanece docs-only (sem Playwright/CI/app code nesta etapa)

### Adicionado — FASE62.0 packs fiscais + meios de pagamento por território (2026-08-19)

- Spec [`FASE62-fiscal-kyc-br.spec.yaml`](specs/phases/FASE62-fiscal-kyc-br.spec.yaml) — AC-62-0-1…5 cobertos
- Domínio `FiscalPackDefinition`, `TerritoryFiscalPackBinding`, `TerritoryPaymentMethodsConfig` (Territory neutro)
- API: `GET /api/v1/fiscal-packs`, `GET|PUT .../fiscal-pack`, `GET|PUT .../payment-methods`
- Persistência InMemory + Postgres (migration `AddTerritoryFiscalConfig`)
- Sem pack: binding Off legado (`IsLegacyDefault`); ativar pack com capability `pix` exige PIX nos meios

### Adicionado — Fluxo de agentes P0/P1 (integridade PR) (2026-08-15)

- `address-bot-review.ps1`: conta só threads inline de review bots; ignora sinalização `arah-*` (`ignored_signal`)
- Template **Pareceres endereçados** em `.agents/templates/pr-body.md` + skill `open-pr` / PR template
- `post-pr-graph.ps1` + step em `agents.yml` → comentário `<!-- arah-pr-graph -->`
- Checklist steward dinâmico (`- [x]` CI/threads quando `audit.ready`) em `agents-pr-steward.yml`
- CLI: `arah-agents.ps1 pr-graph`; testes `scripts/agents/tests/address-bot-review-filter.tests.ps1`
- Doc: [`AGENT_PR_FLOW_INTEGRITY.md`](ops/AGENT_PR_FLOW_INTEGRITY.md) v1.1
- Wiki: remove fetch Google Fonts no layout (system stack) — evita Build & Test Wiki flaky

### Adicionado — Diagnóstico do fluxo de agentes no PR (2026-08-15)

- [`docs/ops/AGENT_PR_FLOW_INTEGRITY.md`](ops/AGENT_PR_FLOW_INTEGRITY.md) — publicação vs consumo, Agent Graph, lacunas de checklist/ready-for-merge e recomendações P0–P2
- Link em `docs/ops/AGENT_OPERATION.md`

### Adicionado — FASE55 v0 merchants/wallets/consumption + TI-0 contratos + fix Dependabot board (2026-08-15)

- Bot review (PR #469): Wallet balance exclui Paid; refresh de projeção; Location `/api/v1/subscriptions/{id}`; seed atômico de ConsumptionMeter; links World Monitor README; docs domínio/API FASE55
- API: `POST /api/v1/merchants/{id}/subscription`, `GET /api/v1/merchants/{id}/consumption`, `GET /api/v1/wallets/{id}` (AC-55-9…11)
- Domínio: `Wallet`, `ConsumptionMeter`; serviços `MerchantCommercialService`, `WalletQueryService`
- TI-0: decisões 1/19/20, ADRs 023/024, política de publicação, fixtures World Monitor, parecer jurídico pending
- CI: `project-board-sync` não falha mais em PRs Dependabot sem `GH_PROJECT_TOKEN`; concurrency por PR (sync-board/wiki)

### Adicionado — Canvas executivo do estado da plataforma (2026-08-15)

- Novo documento: [`docs/ops/EXECUTIVE_CANVAS.md`](ops/EXECUTIVE_CANVAS.md) — síntese para diretoria/produto (o que existe, o que está testado, lacunas, instâncias, estratégia e pipeline)
- Links a partir de `PLATFORM_STATE.md` e `STATUS_FASES.md`
- Clarificações bot-review: WA-N1 API-only; S0 até FASE54 / S1 com FASE55; fence MD040

### Adicionado — Análise fiscal BR + FASE62 proposta (2026-08-15)

- [`docs/compliance/ANALISE_FISCAL_BR.md`](compliance/ANALISE_FISCAL_BR.md) — gaps fiscais/tributários vs o que já está instalado; priorização P0–P2
- [`docs/compliance/PACOTES_FISCAIS_POR_TERRITORIO.md`](compliance/PACOTES_FISCAIS_POR_TERRITORIO.md) — packs + meios de pagamento por território; jornadas implementador/loja/checkout
- [`docs/backlog-api/FASE62.md`](backlog-api/FASE62.md) — Conformidade fiscal & KYC comercial (BR); fatias 62.0–c
- Entrada em `PHASE_QUEUE.yaml` (S1, blocked_by FASE55)

### Adicionado — WA-N1 NaturalAsset ponto (FASE24.0a) (2026-08-10)

- Domínio `NaturalAsset` + `WaterPointDetails` (tipos `SPRING|WATERFALL|POTABLE_WATER`; status `PENDING→PUBLISHED`)
- API `GET/POST /api/v1/territories/{territoryId}/natural-assets` + `POST .../{id}/publish` (Curator)
- Persistência InMemory + Postgres (`natural_assets`); testes `WaterBodyDomainTests` / `WaterBodyHttpIntegrationTests`
- Spec-Id: `water-bodies-curation` (AC-WA-1 parcial ponto, AC-WA-2, AC-WA-6; RIVER/STREAM e sensibilidade deferidos)

### Adicionado — WA-E4 UX curadoria corpos d'água (2026-08-10)

- Flutter Assets: criar corpo d'água (`type=natural` + subtype) com copy de cuidado; lista/curadoria contextual
- Mapa: subtítulo do pin hídrico; l10n pt/en
- Spec-Id: `water-bodies-curation` (AC-WA-* seguem pending até FASE24.0)

### Adicionado — WA-E2 pins/filtros de corpos d'água no mapa (2026-08-09)

- `GET /map/pins`: query `assetSubtypes`; `assetTypes` casa Type **ou** Subtype **só no mapa** (API assets permanece Type-only)
- Pin response: `assetType` / `assetSubtype`; Flutter chip "Corpos d'água" (filtro server-side via `assetTypes`)
- Sensibilidade HIGH/RESTRICTED **fora** deste slice (sem campos em TerritoryAsset; AC-WA-4 permanece pending)
- Spec-Id: `water-bodies-curation`

### Adicionado — WA-E1 tipagem hídrica em TerritoryAsset (2026-08-08)

- Campo `Subtype` em TerritoryAsset (API create/update/response) com allowlist `river|stream|spring|waterfall|well|potable_water` quando `type=natural`
- Domínio: `NaturalWaterSubtype` + migration Postgres `AddTerritoryAssetSubtype`
- Testes de domínio/service/API; docs Assets + CORPOS (WA-E1 ✅)
- Spec-Id: `water-bodies-curation` (slice ponte; NaturalAsset continua FASE24.0)

### Adicionado — Corpos d'água do território no backlog (2026-08-08)

- Realinhamento: [`CORPOS_DAGUA_TERRITORIO.md`](backlog-api/CORPOS_DAGUA_TERRITORIO.md) — rios, córregos, nascentes e fontes como **entidades curáveis** (fora de `Territory`)
- FASE24: tarefa **24.0** (cadastro/curadoria hídrica) + vínculo a observações `WATER`
- Spec draft SDD: [`water-bodies-curation.spec.yaml`](specs/features/water-bodies-curation.spec.yaml) (`Spec-Id: water-bodies-curation`)
- Glossário (`TerritoryAsset`, `NaturalAsset`, `WaterBody` alias, detalhes hídricos) · domain model · MER (`RIVER`/`STREAM` + `WATERCOURSE_DETAILS`)
- Docs funcionais Assets + agente `mapa-lugares`; índices README/STATUS_FASES
- Follow-up review: vocabulário canônico, máquinas de estado distintas (PUBLISHED vs VALIDATED), geometria LineString, sensibilidade HIGH, filter de harness quotado, Agent Graph regenerado

### Alterado — Onda I design app (saldo vendedor) (2026-08-08)

- **APP-DS-17**: Minha loja mostra saldo do vendedor (pendente / pronto / pago) via `GET territories/{id}/seller-balance/me`
- **BFF**: allowlist `seller-balance/me` (+ transactions) na jornada `territories`
- 404 da API tratado como saldo zerado (ledger só após primeira venda paga)
- Análise: `docs/design/ANALISE_DESIGN_VS_APP_FLUTTER.md`

### Alterado — Onda H design app (foto do produto) (2026-08-08)

- **APP-DS-16**: upload de foto na jornada de produto (`media/upload` → `mediaIds` em create/update); remoção limpa mídia no PATCH
- **API**: `UpdateItem` persiste `MediaIds` (substituir/limpar anexos), alinhado ao create
- **Upload**: `MediaRepository` envia MIME type e aceita bytes (compatível com Web)
- **Minha loja**: thumbnail do produto na lista; sem reload pós-edição (evita flash do cache GET BFF 60s)
- Análise: `docs/design/ANALISE_DESIGN_VS_APP_FLUTTER.md`

### Alterado — Onda G design app (produtos, QR PIX, Em breve) (2026-08-05)

- **APP-DS-15**: CRUD de produtos na Minha loja (`/add-product-journey`) via `items` API; listar/editar/arquivar
- **PIX**: `ArahPixPay` com QR scannable a partir do `pixCopyPasteCode` (qr_flutter)
- **Hub Serviços**: tiles Em breve abrem stub `ArahJourneyShell` (`/coming-soon`)
- BFF registry: documenta POST/PATCH items, pay/confirm, payments/enable
- Análise: `docs/design/ANALISE_DESIGN_VS_APP_FLUTTER.md`

### Alterado — Onda F design app (checkout PIX + Mercado/Serviços) (2026-08-05)

- **APP-DS-14**: jornada checkout PIX (`/checkout-journey`) com `ArahJourneyShell` — sacola → recebimento → pagamento → sucesso; wire `pay` + `confirm-payment`
- **Minha loja**: empty state, toggle `payments/enable`, hint informativo de chave PIX (sem inventar PixKey no backend)
- **Hub Serviços**: tiles live/soon em `ArahCard` (ícone + chip alinhados ao design)
- Análise: `docs/design/ANALISE_DESIGN_VS_APP_FLUTTER.md`

### Corrigido — fallback de stats do perfil (2026-08-05)

- `interestsCount` só é preenchido com `interests.length` após stats remotas; lista vazia não força layout de contagens

### Alterado — Onda E design app (motion + stats BFF) (2026-08-05)

- **APP-DS-12**: `ArahMotion` com easing `cubic-bezier(0.16,1,0.3,1)`, press `0.975`, page fade nas rotas push, progresso/AnimatedSwitcher no JourneyShell
- **Perfil**: enriquecimento de stats via `me/profile/stats` + contagem de conexões aceitas
- **Empty/Error**: `ArahEmptyState` centralizado; gate IA verifica curve/pressScale

### Adicionado — Inteligência Territorial / World Monitor no backlog (2026-07-23)

- Pacote C4 evoluído incorporado: handoff em [`docs/handoff/inteligencia-territorial/`](handoff/inteligencia-territorial/) (Hub + 11 decks + notas de pesquisa)
- Decks C4 e *Backlog Atualizado* atualizados com container Intelligence e bloco TI-0…TI-7
- Realinhamento: [`REALINHAMENTO_INTELIGENCIA_TERRITORIAL.md`](backlog-api/REALINHAMENTO_INTELIGENCIA_TERRITORIAL.md)
- Incrementos documentados: [`TI0`](backlog-api/TI0.md)…[`TI7`](backlog-api/TI7.md) (trilha transversal; âncoras FASE23/24/44/53)
- Spec exemplo SDD: [`TI-201-signal-review.spec.yaml`](specs/features/TI-201-signal-review.spec.yaml)
- `PHASE_QUEUE.yaml` + `STATUS_FASES.md` + índice do backlog atualizados
- **Multiagente TI** (consultivos): `signal-scout`, `territorial-analyst`, `source-steward`, `community-brief-writer`, `response-orchestrator`, `intelligence-governance-steward` — coreografia `inteligencia-territorial`; nenhum publica
- `next-phase` ignora `kind: track` / `TI-*` (Bugbot: fila TI não compete com épicos FASE*)
- Label canônica `wave/TI` em `.github/labels.yml`; links cross-dir do handoff C4↔TI; `deck-stage.js` para o Deck Executivo
- Spec TI-201: `when` em AC-TI-201-5 + mapeamento de testes planejados (draft); backlog TI2/TI4 alinhados (stale|expired; EXIF default strip)

### Corrigido — follow-up Bugbot Onda D (2026-07-23)

- Jornada residência: cache do `mediaId` do comprovante (sem re-upload em retry); erros de upload vs solicitação separados
- `ArahErrorState` centralizado no espaço disponível (Feed/Moderação)

### Alterado — Onda D design app (moderação, stats, jornadas, gate IA) (2026-07-23)

- **Moderação**: cards com chips/status e empty/error padronizados
- **Perfil**: `ProfileStatsRow` (contagens ou fallback papel/presença/interesses)
- **Residência**: anexo de comprovante (upload media + referência na solicitação); falha de upload bloqueia envio com feedback
- **Perfil**: presença de curador tratada como residente (não visitante)
- **APP-DS-12**: `ArahErrorState` (Feed/Moderação)
- **APP-DS-13**: `design-ia-gate-check.ps1` com checks estruturais + UTF-8 BOM
- Análise: `docs/design/ANALISE_DESIGN_VS_APP_FLUTTER.md`

### Alterado — Onda C design app (telas núcleo + jornadas) (2026-07-21)

- **JourneyShell** + **ArahButton**; jornada de residência v0 (`/residency-journey`) via banner/membership
- **Mercado**: cards de produto, carrinho e empty states
- **Chat**: bolhas alinhadas (eu à direita) com tokens
- **Shell**: CreatePost/Profile sem Scaffold aninhado; Explorar com chips de ferramentas
- Análise: `docs/design/ANALISE_DESIGN_VS_APP_FLUTTER.md` (APP-DS-07/08/10/11)

### Decidido — ADR-021: design system do app como fonte canônica de UI (2026-07-21)

- [ADR-021](architecture/adrs/ADR-021-design-system-app-canonic.md) (**APP-DS-01** Accepted): canônico = `design-system/handoff` + `ui_kits/app` + `--premium-*`; Flutter deve convergir; `26_FLUTTER_DESIGN_GUIDELINES`, nav em `24_FLUTTER_FRONTEND_PLAN` e `design/app_wireframe_v2.pdf` = legado
- Bottom-nav canônica: Feed · Explorar · Publicar · Serviços · Perfil; TopBar: território + Mensagens + Notificações

### Corrigido — CI design-gate falso positivo em `colors.*` (2026-07-21)

- `design-gate-check.ps1`: match de `Colors.*` / `Color(0x…)` passa a ser **case-sensitive** (`-cmatch`), evitando flagrar `context.appColors` / variável `colors`
- Testes Flutter: ExploreScreen (IA Serviços) e `AppDesignTokens.elevation` alinhados ao shell novo

### Alterado — Alinhamento App Flutter ao design canônico (Onda A+B) (2026-07-21)

- **ADR-021**: design-system (handoff + UI kit + `--premium-*`) como fonte canônica de UI do app
- **Tokens/tema**: paleta floresta premium (`#A6D6B9` / `#0B0C0A`), tipografia Sora + Geist embutidas
- **IA**: bottom-nav Feed · Explorar · Publicar · **Serviços** · Perfil; TopBar território + Mensagens + Notificações
- **Hub Serviços** com categorias live/soon; rota `/notifications`; banner-convite de visitante no feed
- Análise: `docs/design/ANALISE_DESIGN_VS_APP_FLUTTER.md`

### Documentado — Análise profunda Design × App Flutter (2026-07-15)

- Novo `docs/design/ANALISE_DESIGN_VS_APP_FLUTTER.md`: cruzamento tela a tela entre `design-system/` (handoff + UI kit premium) e `frontend/arah.app/`
- Gaps priorizados `APP-DS-01`..`13` (IA Serviços/TopBar, paleta floresta vs teal, tipografia, hub, componentes, jornadas)
- Ondas A–D de alinhamento propostas (fundação → IA → telas núcleo → jornadas)
- `docs/design/AUDITORIA_DESIGN.md` e `docs/_meta/PHASE_QUEUE.yaml` (`design-quality`) apontam para a análise

### Refatorado — Pendências pós-revisão (Ondas 5) (2026-07-03)

- **Wiki CSS**: `globals.css` (~1.4k linhas) fatiado em 16 arquivos temáticos em `frontend/wiki/styles/`; hub de 16 linhas; `postcss-import` no wiki
- **MapPinsService**: montagem de pins do mapa movida de `MapController` para `Arah.Application/Services/Map/MapPinsService.cs` (`MapPin`, `MapPinFilters`); controller 718→458 linhas
- **Flutter onboarding**: widgets extraídos para `presentation/widgets/`; `onboarding_screen.dart` 799→148 linhas
- **Portal**: Jest + testes de `brand` e paleta Tailwind (`npm test`)

### Refatorado — God classes, SOLID e tokens (Ondas 2–4) (2026-07-03)

- **Onda 2 (God classes)**:
  - `PostgresMappers.cs` (~2.2k linhas) → 19 arquivos `partial class` por agregado (zero mudança de comportamento; 127 mappers preservados)
  - `ArahDbContext.cs` (~1.3k linhas, 82 DbSets) → 21 arquivos `partial` de configuração; `OnModelCreating` enxuto delega por agregado
  - `InMemoryDataStore` → separação store/seed (seed extraído para `InMemorySeeder`)
  - `Program.cs` (~730 linhas) → composition root enxuto + extensões (`AddArahObservability/Security/RateLimiting/Swagger`, `UseArahExceptionHandler`, `UseArahPipeline`) com ordem de middleware preservada
  - `ServiceCollectionExtensions` → `AddApplicationServices`/`AddInfrastructure` fatiados em helpers por concern
- **Onda 3 (SOLID / extract method)**: `EventsService.CreateEventAsync` 257→69, `UpdateEventAsync` 122→44; `SellerPayoutService.ProcessPaidCheckoutAsync` 179→75, `CreatePayoutAsync` 147→53; `ChatService.SendTextMessageAsync` 174→45; `FeedController` (`EnforceGeoConvergenceAsync` + `BuildFeedItemResponse` dedup); `MapController.GetPins` 161→74, `GetPinsPaged` 226→106
- **Onda 4 (tokens)**: literais de cor em `frontend/wiki/app/globals.css` mapeados para tokens de `design-tokens.css` (novos tokens semânticos); paletas Tailwind documentadas como *sync-with-tokens* (não convertidas p/ `var()` por causa de modificadores de opacidade do Tailwind v3)
- **Onda 4 (`Result<T>`)**: convenção formalizada em **[ADR-022](architecture/adrs/ADR-022-convencao-sinalizacao-de-erros.md)** (`Result<T>` p/ comandos que falham com motivo; `T?` aceitável p/ consultas "get-or-null"; exceções p/ o excepcional) — evita reescrever ~35 métodos de consulta
- **Docker**: `Dockerfile` raiz copia os 11 novos `Arah.Modules.*.Infrastructure/*.csproj` antes do `dotnet restore` (senão a imagem raiz da API quebra no `publish --no-restore`)
- Build `Arah.sln` Release verde (0 erros)

### Refatorado — Dependency Rule: módulos com Infrastructure separada (Onda 1) (2026-07-03)

- **11 projetos `.Infrastructure` criados** (`Arah.Modules.{Feed,Marketplace,Events,Map,Chat,Subscriptions,Moderation,Notifications,Alerts,Assets,Connections}.Infrastructure`): EF Core/Npgsql e repositórios Postgres saíram dos csproj principais dos módulos
- **`Arah.Application` não depende mais de EF Core** (transitivamente): `packages.lock.json` sem `EntityFrameworkCore`; a camada Application referencia apenas Domain + Application.Interfaces de cada módulo
- **`Arah.Api`** referencia os 11 projetos `.Infrastructure` para composição (DI de `*Module` / DbContexts)
- **`Arah.Application.csproj`**: referência duplicada a `Arah.Domain` removida; ItemGroups consolidados
- Build `Arah.sln` Release verde (0 erros)

### Removido / Refatorado — Limpeza Clean Architecture (Onda 0) (2026-07-03)

- **Diretório órfão removido**: `backend/Arah.Tests/` (duplicava arquivos de `backend/Tests/Arah.Tests/` e não estava em nenhuma solution)
- **Solution morta removida**: `Araponga.sln` na raiz (apontava para projetos `Araponga.*` inexistentes; a solution ativa é `Arah.sln`)
- **Testes duplicados removidos**: `MarketplaceServiceTests.cs` e `MarketplaceSearchServiceEdgeCasesTests.cs` de `backend/Tests/Arah.Tests/Application/` — as versões canônicas vivem em `backend/Tests/Arah.Tests.Modules.Marketplace/Application/`
- **Entidade e interface órfãs removidas** (duplicatas pré-modularização): `Arah.Domain.Marketplace.StoreRatingResponse` e `Arah.Application.Interfaces.IStoreRatingResponseRepository` — o código ativo (RatingService, repositórios InMemory/Postgres, DI) usa as versões de `Arah.Modules.Marketplace.Domain` / `Arah.Modules.Marketplace.Application.Interfaces`
- **DRY na wiki**: páginas `app/page.tsx`, `app/docs/[slug]/page.tsx`, `app/docs/[...slug]/page.tsx` e `app/docs/[slug]/content-sections.tsx` deixam de duplicar `getDocContent`/`getYamlContent`/`processMarkdownLinks`/`getTextContent` locais e passam a reutilizar `lib/document.ts` (`processMarkdownContent`, `getYamlContent`) e `lib/markdown.ts`. `processMarkdownContent` foi estendido com verificação `stat`-antes-de-`read` (null silencioso para arquivos ausentes) e processamento opcional de blocos Mermaid (`processMermaid`); novo helper `getYamlContent` centraliza a leitura de YAML
- Build `Arah.sln` verde; testes da wiki (jest) e `type-check` verdes

### Corrigido — Craftsmanship no tooling do Agent Graph (aplicando as próprias skills de review) (2026-07-03)

- **DRY**: helpers de leitura YAML duplicados entre `export-agent-graph.ps1` e `validate-agent-graph.ps1` extraídos para `scripts/agents/yaml-lite.ps1` (fonte única, ambos dot-source)
- **Falsos positivos de órfã**: `agent-activate`, `agent-metrics`, `domain-consult` e `parallel-attempt` declaram `activation:` (orchestrator/workflow/cli); o validador deixa de marcá-las como órfãs (acionadas fora da coreografia de paths)
- **Dogfooding**: `craft-review-check.ps1` passa a reconhecer `.ps1/.psm1/.mjs/.cjs/.py` como código — antes ignorava a própria linguagem do tooling do Ará
- **Lacuna de testes fechada**: `scripts/agents/tests/agent-graph.tests.ps1` (PS puro, sem Pester) cobre `yaml-lite`, `choreography-parser` e a detecção do `craft-review`; `craft-review-check.ps1` agora é dot-sourceável (execução principal guardada)
- Agent graph regenerado e validado (`-Strict`: 0 erro, 0 aviso)

### Corrigido — Apontamentos de bots no PR do Agent Graph (#432) (2026-07-03)

- **MCP `globToRegex`** (bug real pego por teste novo): `*`→`[^/]*` corrompia o `.*` inserido por `**`, então `backend/**` não casava subpaths; corrigido com sentinelas (runtime PS já estava correto via `[regex]::Escape`)
- **MCP ignora regras de evento**: `matchRulesForPath` pula `when: pull_request` (ex.: `pr-always`), não reporta mais `qa`/`pr-steward` para paths locais arbitrários
- **CodeQL (mjs)**: `globToRegex` passa a escapar `\` no conjunto de metacaracteres
- **`.mmd` puro**: `Build-Mermaid` não embrulha mais em cercas ```` ```mermaid ````; arquivo renderiza no Mermaid Live/como `.mmd`
- **Validador — integridade referencial sempre roda** (não só quando não há erros); **catálogo de skills pelo campo `id:`** do manifest (não pelo filename)
- **`choreography-parser`**: regras sem `paths` deixam de sumir silenciosamente — entram na lista e o check "regra sem paths" do validador as flagra
- **`craft-review-check`**: `git fetch` segue `$BaseRef` (não `origin/main` fixo), evitando diff vazio que mascararia o aviso de "mudança sem teste"
- **CI `agents-validate.yml`**: `persist-credentials: false` nos checkouts; paths de `push` incluem `CODEOWNERS`/`agents-validate.yml`/`agents.yml`; novo job roda os testes PS + Node
- **Docs**: link `arah-craft/SKILL.md` corrigido (`../../../` para a raiz do repo)
- Testes novos: `scripts/agents/tests/mcp.test.mjs` (Node) e MCP tornado importável (loop stdio só em execução direta)

### Adicionado — Skill de craftsmanship (Uncle Bob) acionada pelos agentes no ciclo projetar→desenvolver→testar (2026-07-03)

- **Nova skill `craft-review`** (`.skills/craft-review.skill.yaml`): disciplina Clean Code/Clean Architecture/SOLID/TDD em três fases (projetar, desenvolver, testar), complementando `architecture-review` (fronteiras/ADR) e `code-review` (checklist de PR)
- **Script `scripts/agents/craft-review-check.ps1`** (soft): imprime o checklist por fase e avisa sobre mudança de código sem teste; `-Strict` promove a gate duro; wired em `invoke-skill.ps1`
- **Skill de descoberta do Cursor** `.cursor/skills/arah-craft/` para o agente interativo carregar sob demanda ao projetar/codar/testar
- **Fiação nos agentes**: `craft-review` adicionada a `solutions-architect`, `backend`, `flutter`, `web` e `qa`
- **Coreografia**: novas rules `craft-backend`/`craft-flutter`/`craft-web` (invocam `craft-review` no desenvolvimento; `solutions-architect` co-ativado no backend); `pr-always` passa a invocar `craft-review` no `qa`; `core-control-plane`/`architecture-docs` incluem `craft-review` no `solutions-architect`
- **`choreograph-agents.ps1`**: `skill_invocations` agora é sempre registrado (plano auditável), independente de `-ExecuteAutonomy` (que passa a controlar só a execução)
- Agent graph regenerado (25 skills, 18 rules); `AGENTS.md` e `docs/ops/AGENT_OPERATION.md` atualizados

### Adicionado — FASE55 monetização: fluxo de pagamento + ledger unificado + FeeSplitRule Postgres (DOD-05/06/07) (2026-07-02)

- **DOD-05 — `PaymentService`**: transição de pagamento `Created → AwaitingPayment → Paid`; após confirmar, delega o ledger a `SellerPayoutService.ProcessPaidCheckoutAsync`
- **`IPaymentGateway`** + **`MockPaymentGateway`**: abstração de cobrança (PIX/Stripe) espelhando o padrão de `IPayoutGateway`
- **Endpoints**: `POST /api/v1/transactions/{id}/pay`, `POST /api/v1/transactions/{id}/confirm-payment`; webhook mock `POST /api/v1/webhooks/checkout/mock-approved` (dev/testes)
- **Domínio**: `Checkout.MarkAsAwaitingPayment()` e `Checkout.MarkAsPaid()` com guardas de transição; AC-55-8 na spec FASE55
- **DOD-06 — estorno no ledger**: `SellerPayoutService.ReversePaidCheckoutAsync` persiste `FinancialTransaction` tipo `Refund` (append-only), cancela `SellerTransaction` pendente e reverte `SellerBalance`/`PlatformFinancialBalance`; `RefundService` delega ao ledger antes de marcar `Refunded`
- **DOD-07 — FeeSplitRule Postgres**: `FeeSplitRuleRecord`, `PostgresFeeSplitRuleRepository`, migration `AddFeeSplitRules`; branch Postgres passa a usar persistência real
- **Testes**: `PaymentServiceTests` (unit), `RefundLedgerIntegrationTests` (pay → confirm → refund → ledger) e casos HTTP em `TransactionsControllerTests`
- **Hardening (revisão de bots #431)**: confirmação valida que o pagamento pertence ao checkout (`PaymentStatusResult.CheckoutId`); `InitiatePaymentAsync` faz commit da transição `AwaitingPayment` (persistência no Postgres); confirmação de checkout já pago reprocessa o ledger de forma idempotente (auto-recuperação); estorno marca `Refunded` no mesmo commit da reversão do ledger (atomicidade/idempotência) e persiste status `Completed` das transações de estorno antes do `AddAsync`; `MockPaymentGateway` singleton e thread-safe (estado sobrevive entre requisições); `IPaymentGateway` mock só fora de produção (`UnavailablePaymentGateway` em produção); `PostgresFeeSplitRuleRepository` compara `RevenueType` case-insensitive

### Corrigido — Design quality epic #427: DSG-03 devportal tokens + DSG-05 portal a11y (2026-07-02)

- **DSG-03**: tokens forest/surface/dark-text em `frontend/shared/styles/design-tokens.css`; devportal deriva `--bg`, `--text`, `--accent` etc. dos tokens compartilhados; `semantic-colors.css` e `color-depth-system.css` reescritos sem hex e importados em `devportal.css`
- **DSG-05**: portal landing — skip link (`skip-to-content`), landmark `main`, `aria-label` na navegação e links externos, `role="banner"` no header, alt descritivo na imagem da hero
- `docs/design/AUDITORIA_DESIGN.md` atualizado (DSG-03/05 ✅)

### Alterado — Contexto em camadas + comunicação passiva entre agentes (otimização de consumo de API) (2026-07-02)

- **`.cursorrules` v2.0**: de ~60 KB always-apply para núcleo de ~4 KB (princípios, guardrails, ponteiros) — redução de ~95% do contexto fixo injetado em cada requisição do Cursor
- **Regras escopadas por glob** em `.cursor/rules/`: `backend-standards.mdc` (`backend/**`), `frontend-design.mdc` (`frontend/**`), `docs-organization.mdc` (`docs/**`, `*.md`) — só entram no contexto quando arquivos correspondentes são tocados
- **Hook `stop` passivo** (`.cursor/hooks/domain-review.ps1`): continua gerando os pareceres em `.cursor/domain-review.md`, mas não injeta mais `followup_message` — elimina o turno extra de modelo (rodada completa de API) a cada interação; CI (`agents.yml`) permanece a instância autoritativa publicando pareceres no PR
- **`domain-agents-autonomy.mdc`**: de `alwaysApply: true` para escopo `backend/**`,`frontend/**`; instrui leitura do parecer por arquivo (comunicação passiva)
- **Novas skills Cursor** (descoberta sob demanda): `arah-open-pr` e `arah-domain-consult` em `.cursor/skills/`
- **`AGENTS.md` v2.0**: enxugado de ~15 KB para ~5 KB; tabelas de SDD, coreografia e skills movidas para `docs/ops/AGENT_OPERATION.md` (PR 14)
- **Lição LIC-004** em `docs/LICOES_APRENDIDAS.md` — contexto fixo e comunicação ativa entre agentes inflam consumo de API

### Corrigido — Harness local com stack Arah em execução (2026-07-02)

- **`scripts/harness/stop-arah-local-processes.ps1`**: encerra `Arah.Bff`/`Arah.Api` órfãos antes de `dotnet build` no harness — evita falso `MSB3027` (exe locked) que cascateava em falhas de teste
- **`run-harness.ps1`**: invoca o script automaticamente antes de comandos `dotnet build`

### Corrigido — Apontamentos de revisão do PR 426 (2026-07-02)

- **Harness**: filtros `dotnet test` com `|` nas specs FASE56/58/61 agora entre aspas simples — o PowerShell interpretava o `|` como pipe e quebrava o comando
- **Harness (spec-before-code)**: specs `draft` validam estrutura mas **pulam** `scripts`/`commands` — fases sem implementação (FASE56–61) não falham mais o CI com "no test matches filter", `flutter test` ausente ou health check de instância não provisionada
- **`validate-specs.ps1`**: regex do bloco `acceptance` sem modo singleline — o capture não vaza mais para `harness:`/`guardrails:`, evitando falso `covered_by`/`evidence` no último AC
- **Coreografia**: regra `community-connections` cobre os paths de frontend do manifest (`features/{chat,connections,notifications}`); `design-ux.agent.yaml` sincronizado com `frontend/**/tailwind.config.ts`
- **Docs**: Estatísticas de `LICOES_APRENDIDAS.md` atualizadas (LIC-002/003); `specs/README.md` generaliza o runner de cobertura por stack; `AGENT_QUICKSTART.md` inclui suítes `Arah.Tests.Modules.*`; checklist backend menciona caminho `manual`/`evidence`
- **`agent-metrics.ps1`**: regravado com BOM UTF-8 (PS 5.1 renderizava acentos como mojibake)

### Adicionado — Validação da estratégia de agentes vs mercado + cobertura completa de domínios (2026-07-02)

- **`docs/ops/AGENT_STRATEGY_VALIDATION.md`** — benchmark da malha de agentes contra práticas de mercado 2026 (GitHub Spec Kit, AWS Kiro/EARS, padrão AGENTS.md/AAIF, multi-agente com permissão mínima e merge humano): estratégia conforme em todos os pilares; gaps e recomendações priorizadas (P0: specs FASE56–61 antes de código, gate `covered_by`; P1: EARS nos acceptance, passo clarify; P2: métricas de efetividade, worktrees paralelos)
- **`docs/ops/AGENT_QUICKSTART.md`** — guia de operação por agentes para novos devs: fluxo dia a dia, CLI, DoD resumido, como estender a malha (novo agente/skill/fase), guardrails
- **4 novos agentes de domínio** (fechando cobertura dos módulos do backend): `feed-conteudo` (Feed/Events/Media), `mapa-lugares` (Map/Assets/Geo), `comunidade-conexoes` (Chat/Connections/Notifications/Alerts), `identidade-privacidade` (Users/Auth/Policies/LGPD — co-ativa agente `security`)
- **Coreografia v2** (`.agents/choreography.yaml`): regras `feed-content`, `map-places`, `community-connections`, `identity-privacy`; regra `federation-handoff` agora cobre código de federação em runtime (`FederationController`, `Arah.Core/Application/Federation*`)
- **Referências quebradas corrigidas**: criado specialist `postgresql` (citado por `backend.agent.yaml`); `docs-steward` sem `CHANGELOG.md` de raiz; `agent-operation.spec.yaml` sem contagem hardcoded de agentes/skills
- **Integridade referencial de manifests** (LIC-003): `validate-manifests.ps1` agora falha se `consult.domain`, `consult.specialists` ou `skills` de um agente referenciarem manifests/skills inexistentes — referência fantasma quebra o CI
- **Specs FASE56–61 autoradas** (spec-before-code, P0 da validação): `FASE56-transparency`, `FASE57-cockpit`, `FASE58-multi-instance`, `FASE59-federation`, `FASE60-implementer-app`, `FASE61-territorial-capital` em `docs/specs/phases/` — acceptance em EARS, `status: draft`; `PHASE_QUEUE.yaml` com `spec_id` nas fases 54–61
- **Gate DOD-09 implementado**: `validate-specs.ps1` falha AC `status: covered` sem `covered_by` e `status: manual` sem `evidence` (retrofit: AC-55-7 com `covered_by`, AC-52-5 corrigido para `manual`); retrospectiva DoD atualizada
- **Template de spec em EARS**: `_template.spec.yaml` documenta `when`/`then` + `status`/`covered_by`/`evidence`; passo **clarify** obrigatório nos checklists de `spec-steward` e `backend`
- **Novas skills de operação**: `agent-metrics` (`scripts/agents/agent-metrics.ps1` — PRs, tempo→ready-for-merge, apontamentos de bot/PR, pareceres de domínio) e `parallel-attempt` (`scripts/agents/parallel-attempt.ps1` — best-of-N em git worktrees isolados)
- Catálogos atualizados: `.agents/README.md` completo (12 operacionais + 11 domínio + 6 especialistas), `AGENTS.md` (tabelas consultivos/coreografia/referências), `.cursor/rules/domain-agents-autonomy.mdc` (mapeamento), `docs/ops/PLATFORM_STATE.md` (29 agentes + 22 skills)
- `docs/specs/README.md` — lista todas as specs (inclui platform/harness) e sinaliza pendência spec-before-code de FASE56–61; pasta `docs/specs/features/` criada

### Adicionado — Agente autônomo de Design (UX/UI) (2026-07-02)

- **Novo agente de domínio `design-ux`** (`.agents/domain/design-ux.agent.yaml`): especialista consultivo que garante identidade high-premium, acessibilidade (WCAG AA), mobile-first e uso de tokens (nunca cor hardcoded), em web e Flutter
- **Coreografia** (`.agents/choreography.yaml`): regra `design-ux` aciona o agente automaticamente ao tocar em `frontend/**`, tokens compartilhados, `docs/design/**` e `docs/**/design*` — parecer local (hook `stop`) e no PR (workflow `agents.yml`/Agents Orchestrate; o gate roda em `agents-gates.yml` via `run-gates.ps1`)
- Catálogo atualizado: `AGENTS.md` (consultivos + tabela de coreografia), `.cursor/rules/domain-agents-autonomy.mdc` (mapeamento), `docs/ops/PLATFORM_STATE.md` (24 agentes)
- **Auditoria** `docs/design/AUDITORIA_DESIGN.md` — 8 gaps mapeados (DSG-01..08) com evidência, severidade e ordem de correção
- **Corrigido DSG-01 (wiki)**: 5 cores arbitrárias `bg-[#...]` no Mermaid fullscreen → classes configuradas `bg-accent`/`bg-link` (`frontend/wiki/app/mermaid/fullscreen/page.tsx`)
- **Corrigido DSG-01b (wiki)**: 22 hex nos `themeVariables` do Mermaid (2 componentes) → adapter `lib/mermaid-theme.ts` derivando o tema dos design tokens (descoberto pelo próprio gate DSG-08)
- **Corrigido DSG-02 (Flutter)**: `Color(0xFF228B22)`/`Colors.orange` fora do tema no onboarding → `AppDesignTokens.territoryBoundary`/`locationPin` (`propose_territory_sheet.dart`, `onboarding_screen.dart`)
- **Gate DSG-08**: `scripts/agents/design-gate-check.ps1` integrado ao `run-gates.ps1` (QA) — falha o PR se arquivo de frontend alterado tiver cor hardcoded (Tailwind `[#...]`, hex inline, CSS fora de `--token:`, `Color(0x...)`/`Colors.*` fora do tema)
- Backlog `docs/_meta/PHASE_QUEUE.yaml` — entrada `design-quality` (P1) para DSG-03..07 (devportal→tokens, espaçamento 8px, a11y landing, unificar glass, contraste syntax)
- Lição `docs/LICOES_APRENDIDAS.md` LIC-002 — regressão de cores exige agente + gate de design, não só diretriz

### Retrospectiva DoD — gaps de fases anteriores (2026-07-02)

- `docs/backlog-api/RETROSPECTIVA_DOD_GAPS.md` — auditoria das entregas anteriores à nova Definition of Done, com 10 itens acionáveis (DOD-01..10) priorizados
- **DOD-01**: `scripts/harness/validate-specs.ps1` passa a aceitar root `status: completed` (antes rejeitava FASE52/53 concluídas)
- **DOD-02**: `FASE53-arah-core.spec.yaml` — 10 ACs anotados com `covered_by` (unit + integração Core/Federation já existentes)
- **DOD-03**: `FASE54-iac.spec.yaml` — ACs de script com `status: manual` + `evidence`; `AC-54-4` com `covered_by`
- **DOD-04**: `FASE52-cicd.spec.yaml` — ACs de workflow com `status: manual` + `evidence`
- Fila `docs/_meta/PHASE_QUEUE.yaml` — entrada `dod-retrofit` (P1) para os itens abertos (DOD-05..10: PaymentService, unificação de ledger, Postgres, backfill de spec por risco, gate `covered_by`, evidência CI)
- `spec-validate` verde (6 specs)

### Adicionado — FASE55 payout consolidado + estorno (2026-07-02)

- **Estorno (AC-55-6)**: `POST /api/v1/transactions/{id}/refund` — reverte fee e split proporcionalmente; idempotente (só `Paid` → `Refunded`, segundo estorno retorna 409). `RefundService` + `CheckoutStatus.Refunded`
- **Payout consolidado (AC-55-5)**: `GET /api/v1/territories/{id}/payouts/consolidated?from=&to=` — agrega o split das transações pagas (exclui estornadas e fora do período) por destinatário. `PayoutConsolidationService` (read-model sobre checkouts)
- **DRY**: matemática de split extraída para `FeeSplitCalculator` (fonte única, banker's rounding + reconciliação); `TransactionQuoteService` e os novos serviços passam a usá-la
- Testes: `TransactionsControllerTests` (+4 refund: reverte, idempotente, não-pago 400, inexistente 404), `TerritoryPayoutsControllerTests` (+3: consolida/exclui refunded+fora do período, vazio, `from>to` 400)
- Spec `FASE55-monetization` — AC-55-5/6 `covered`; harness roda filtro `TerritoryPayoutsController`
- 22/22 testes FASE55 verdes
- **Dívida sinalizada**: nenhum código de produção leva `Checkout` a `Paid` (sem `PaymentService`/webhook); payout/refund unificar futuramente com `SellerPayoutService`/ledger `FinancialTransaction` (ver backlog retrospectiva DoD)

### Testes — FASE55 fechando ACs com evidência (2026-07-02)

- `TransactionsControllerTests` — integração HTTP de `POST /transactions/{id}/quote` (AC-55-2) e `GET .../receipt` (AC-55-3): 200 com split, 404 inexistente, 400 quando não pago, reconciliação soma==taxa
- `FeeSplitRuleTests` — imutabilidade/versionamento (AC-55-4): soma 100%, supersede uma via só, não ativa antes da vigência
- `TransactionQuoteServiceTests` — banker's rounding + reconciliação (sem centavo perdido)
- Spec `FASE55-monetization` anotada com `covered_by` por AC; harness roda filtros `TransactionsController` e `FeeSplitRule`
- 15/15 testes FASE55 verdes (`dotnet test --filter TransactionsController|FeeSplitRule|TransactionQuote`)

### Adicionado — Agentes de domínio autônomos + Definition of Done (2026-07-02)

- **Autonomia local**: hook `stop` (`.cursor/hooks.json` → `.cursor/hooks/domain-review.ps1`) aciona os agentes de domínio a cada interação, sem gatilho manual, gerando pareceres em `.cursor/domain-review.md`
- **Autonomia no CI**: `agents.yml` publica os pareceres de domínio como comentários (`post-domain-consult.ps1 -PostComment`) em todo PR `opened`/`synchronize`
- `scripts/agents/domain-autoreview.ps1` — resolve coreografia sobre o `git diff`, gera pareceres e evidência (idempotente por conjunto de mudanças)
- `.cursor/rules/domain-agents-autonomy.mdc` — rule `alwaysApply` com DoD + consulta de domínio obrigatória
- `docs/governance/DEFINITION_OF_DONE.md` — DoD formal (rigor total): AC↔teste, evidência, parecer de domínio endereçado
- Pareceres de domínio enriquecidos (checklists acionáveis) em `monetizacao-split`, `carteira-arata`, `mercado-economia`
- Cobertura de paths corrigida em `choreography.yaml` (Financial, Application/Services/Marketplace, Items)
- **Fix**: matcher de glob (`Test-PathMatchesGlob`) agora trata `**` em qualquer posição; parser de block scalar (`enrich:`/`validate:`) corrigido (`(?ms)` → `(?m)`)

### Documentação — FASE54/FASE55 sync (2026-06-30)

- `docs/ops/PILOT_STAGING_CONFIG_TODO.md` — checklist config manual (secrets, Stripe, board)
- `docs/ops/CI_CD_PIPELINE.md` — passo FASE54 no deploy staging
- `docs/API.md` — Core, transações, planos comerciais
- `docs/backlog-api/README.md`, `STATUS_FASES.md` — status 52–55 atualizado
- `docs/ops/PLATFORM_STATE.md` — prioridade S0 atual

### Adicionado — FASE55 monetização v0 (2026-06-30)

- `FeeSplitRule` versionada + seed por território
- `POST /api/v1/transactions/{id}/quote` e `GET .../receipt`
- `GET /api/v1/territories/{id}/plans` (planos comerciais)
- Gate comercial: `CommercialStoreGateService` bloqueia pagamentos sem `MarketplaceAdvanced`

### Adicionado — FASE54 provisionamento piloto (2026-06-30)

- `PilotAdminBootstrapHostedService` — SystemAdmin em Postgres staging (`Pilot__BootstrapAdminEnabled`)
- Scripts: `verify-pilot-instance.ps1`, `get-pilot-admin-token.ps1`, `backup-pilot-db.ps1`, `verify-stripe-sandbox.ps1`
- Deploy staging CI — passo FASE54 pós-health (registro Core + heartbeat + JWT)
- HTTPS opcional — Caddy profile em `infrastructure/pilot/`

### Adicionado — Fechamento de fases S0 e FASE54 piloto (2026-07-01)

- FASE53 ✅ — token de instância, `POST /core/releases`, `ICoreAvailabilityCache`
- `close-completed-phases.ps1` / `github-project close-phases` — fecha issues completed em ordem
- FASE54 iniciada — `infrastructure/pilot/`, spec `FASE54-iac`, script `register-core-instance.ps1`
- `Test-PhaseCompleteFromMeta` — meta YAML como fonte de conclusão

### Adicionado — FASE53 Arah Core MVP (2026-07-01)

- Registro de instância com par RSA (`RegisterCoreInstanceResponse` + `PublicKeyPem`)
- Diretório global: `POST/GET /api/v1/core/directory/territories`
- Federação base: `POST/GET /api/v1/federation/identity`
- Testes Core: 13 passando (unit + integração)
- FASE52 marcada completa em `PHASE_ROADMAP_META.yaml`

### Adicionado — Project board operacional completo (2026-07-01)

- `sync-status` — mapeia colunas Status (Backlog/Ready/In Progress/Done) no Project #3
- `dedupe-backlog` — fecha issues `epic/phase` duplicadas (REST)
- `Remove-OrphanProjectDrafts` — remove drafts quando issue canônica existe no board
- `export-phase-status` — 49 fases, REST paginado, summary + issue links
- `.github/phase-status.generated.json` — snapshot atualizado (16 done, 33 com issue aberta)
- Workflow `project-board-sync` — concurrency, export + commit do snapshot no dispatch

### Adicionado — GitHub Project PAT + bootstrap real (2026-07-01)

- **Causa raiz**: `GITHUB_TOKEN` não acessa Projects v2; bootstrap falhava silenciosamente
- GraphQL `Ensure-ProjectV2Bootstrap` + secret `GH_PROJECT_TOKEN` (PAT classic `project`+`repo`)
- Workflow dedicado `project-bootstrap.yml` (workflow_dispatch)
- `phase-status` como artifact CI; repo guarda só `project_number`/`project_url`
- `actions/add-to-project` em novas issues com `epic/phase`

### Adicionado — GitHub Project bootstrap (2026-07-01)

- `github-project bootstrap` — pipeline completo (Project v2, views, board, phase-status)
- `GitHub-ProjectApi.ps1`, `sync-project`, `reconcile`; workflow `project-board-sync.yml`
- `.github/phase-status.generated.json` — snapshot operacional das fases 52–61
- `PHASE_QUEUE.yaml` — `frente`, `spec_id`, deps federação (FASE58→infra, FASE59→Core+58)
- Coreografia: regras `infra-deploy` e `federation-handoff`

### Adicionado — Gestão via GitHub (Issues, Project, labels) (2026-07-01)

- `.github/labels.yml`, `.github/milestones.yml`, `.github/project/arah-sustentacao.yml`
- Templates `phase-epic.yml`, `config.yml` (issue chooser)
- Scripts: `sync-github-labels`, `sync-github-milestones`, `backlog-to-issue`, `github-project`, `export-phase-status`
- Workflow `github-sync.yml`; docs/ops/GITHUB_PROJECT_MANAGEMENT.md
- `next-phase` cria Issues `[Epic]` com labels wave/priority + milestone

### Adicionado — Coreografia + LikeC4 + domínio consultivo (2026-07-01)

- **`.agents/choreography.yaml`** — regras de co-ativação (Core, specs, marketplace, governance, monetization, PR sempre qa+pr-steward)
- **`choreograph-agents.ps1`**, **`post-domain-consult.ps1`**; `run-agent-activation` integrado
- Skills **`likec4-export`**, **`domain-consult`**; export LikeC4 + tokens design system
- **`docs/architecture/likec4/`** — modelo C4; CLI `arah-agents choreograph`
- Domain agents com `scope.paths` e parecer consultivo automático em PR

### Adicionado — Solutions Architect + ADRs (2026-07-01)

- Agente **`solutions-architect`** (Uncle Bob, LikeC4, consultivo)
- Skill **`register-adr`** + `scripts/agents/register-adr.ps1`
- ADRs individuais: `docs/architecture/adrs/` + **`ADR-REGISTRY.yaml`**
- **ADR-020**: Arah Core como control plane separado (FASE53)
- Gate `architecture-review-check.ps1` em `run-gates`
- Label `area/architecture`; co-roteamento automático em PRs estruturais

### Adicionado — Agentes SDD + Arah Core (2026-07-01)

- Co-roteamento orquestrador (`area/spec`, `co_route` para specs/Core)
- Domain `control-plane`, specialist `core-control-plane`
- Skills `spec-author`, `harness-run`; gate `spec-gate-check.ps1`
- Checklist dedicado `spec-steward`; agentes backend/qa/pr-steward/release/planner evoluídos

### Adicionado — Spec-Driven Design + Harness (2026-07-01)

- `docs/specs/` — specs YAML com critérios de aceite (FASE52, FASE53, operabilidade, agentes)
- `docs/_meta/SDD_AND_HARNESS.md`, `docs/ops/PLATFORM_STATE.md`
- Scripts `scripts/harness/validate-specs.ps1`, `run-harness.ps1`
- Workflow `.github/workflows/spec-harness.yml`
- Agente `spec-steward` + skill `spec-validate`
- CLI: `arah-agents harness`, `spec-validate`

### Adicionado — FASE53 Arah Core (início) (2026-07-01)

- Projeto `backend/Arah.Core` — entidades control plane (Instance, Release, HealthCheckReport)
- Endpoints `api/v1/core/instances`, heartbeat, releases
- Testes unitários em `Arah.Tests.Core`

### Adicionado — Operação por agentes (2026-06-30)

- `AGENTS.md`, `.agents/`, `.skills/`, `CODEOWNERS`, templates e scripts em `scripts/agents/`
- [docs/ops/AGENT_OPERATION.md](./ops/AGENT_OPERATION.md), [docs/_meta/DOC_TAXONOMY.md](./_meta/DOC_TAXONOMY.md)
- Workflow `.github/workflows/agents-validate.yml`
- Handoff HTML: [Operacao por Agentes](./handoff/Operacao%20por%20Agentes%20-%20Arah.dc.html)

### Adicionado — Sustentação Operacional C4 (2026-06-30)

- Pacote **Arquitetura C4 Arah** em `docs/handoff/arquitetura-c4/` (7 documentos HTML interativos)
- [Realinhamento Sustentação Operacional](./backlog-api/REALINHAMENTO_SUSTENTACAO_OPERACIONAL.md)
- Fases **52–61**: CI/CD, Core, IaC, monetização open-core, transparência, cockpit, operação, federação, capital
- Onda **S (Sustentação)** no roadmap — precede economia local (F17–19) até go-live piloto

### Alterado — Prioridades (2026-06-30)

- FASE15 reposicionada como base para billing comercial (FASE55)
- Economia local (F17–19) rebaixada de P0 para P1 até território-piloto no ar
- Roadmap v3.2 e backlog README atualizados

- Reorganização federal da documentação (estrutura por domínios, unificação de duplicados, archive de PRs).
- Changelog unificado (conteúdo de 40_CHANGELOG incorporado).

### Adicionado - App (Flutter): entregas recentes (2026-06)

- ✅ **Documentação de Arquitetura C4** publicada no DevPortal (`/architecture/`) e referenciada no Wiki (`docs/14_C4_ARCHITECTURE.md`).
- ✅ **Governança/Votações no app**: nova jornada `governance` no BFF (proxy para `api/v1/territories/{id}/votings`) e tela de votações (listar com filtro de status, votar inline, ver resultados, criar votação).
- ✅ **Criação de eventos no app**: formulário com início/término (date/time pickers) e local, via jornada `events/create-event`.
- ✅ **Deep-links no mapa**: toque no pin abre detalhes e navega para evento/asset/alerta/feed (tratamento de toque no nível do mapa).
- ✅ **Login com Google na UI**: botão "Entrar com Google" no fluxo de login (requer `GOOGLE_SIGN_IN_CLIENT_ID` + config Firebase para E2E).
- ✅ **Perfil — ações funcionais**: "Meu território" abre o seletor de território, "Notificações" leva à aba de notificações, e atalho "Governança" no menu de configurações (antes eram no-op).
- ✅ **Busca de territórios**: campo de busca no seletor (Explorar e folha "Meu território") usando a jornada `territories/search` — encontrar território por nome/cidade sem depender de geolocalização.
- ✅ **Busca de território no onboarding**: novo usuário pode buscar, selecionar e concluir o onboarding sem conceder localização (antes a conclusão dependia de geolocalização).
- ✅ **Detalhe de post**: tocar num card do feed abre a tela "Publicação" com conteúdo completo, todas as mídias, autor/data, contadores e ações (curtir/comentar/compartilhar/excluir).
- ✅ **GET de post único** (`feed/post-detail`): novo endpoint na API + jornada BFF que retorna um post no formato de item do feed; o deep-link de pin `post` no mapa agora abre o detalhe direto (rota `/post`), com modo *fetch* na tela quando o post não está no feed carregado.
- ✅ Documentação sincronizada: `README.md`, `docs/STABLE_RELEASE_APP_ONBOARDING.md`, `docs/FEATURE_MATRIX_API_BFF_APP.md`.

### Alterado - Fase 12 Encerrada (2026-01-25)

- ✅ **Fase 12 declarada 100% encerrada.** Todas as funcionalidades críticas entregues; melhorias contínuas (cobertura >90%, P95 &lt; 200ms) fora do escopo de fechamento.
- ✅ **FASE12.md**, **FASE12_RESULTADOS.md**: status 100%, tabelas atualizadas, conclusão e próximos passos do projeto (Fase 13+).
- ✅ **README.md**, **MAPA_FASES.md**, **02_ROADMAP.md**, **backlog-api/README.md**: Fase 12 **100% (encerrada)**; MVP Essencial **100% completo**.

---

### Adicionado - Fase 12 Próximos Passos (2026-01-25, branch `feature/fase12-proximos-passos`)

- ✅ **UserProfileStatsServiceTests** (7 testes): `GetStatsAsync` com repositórios null/parciais, agregação de posts/eventos/participações/memberships, exclusão de Visitor sem verificação.
- ✅ **TerritoryMediaConfigServiceEdgeCasesTests** (6 testes): `GetConfigAsync` (cria default, retorna existente), `UpdateConfigAsync` (mismatch território → exceção, válido → salva), `GetEffectiveContentLimitsAsync` / `GetEffectiveChatLimitsAsync`.
- ✅ **FASE12_RESULTADOS.md**: atualizado com ações realizadas e referência à branch e aos novos testes.

---

### Alterado - Fase 12 Documentação (2026-01-25)

- ✅ **FASE12.md**: status atualizado para ~98%; "Resumo da Fase 10" e "Critérios da Fase 10" corrigidos para Fase 12; tabelas de implementação alinhadas.
- ✅ **FASE12_RESULTADOS.md**: documento completo com métricas finais, referências, links para FASE12/README/MAPA_FASES/02_ROADMAP e implementação (compression, testes Analytics, FeatureFlag, MediaStorageConfig, UserPreferences).
- ✅ **README.md**, **MAPA_FASES.md**, **02_ROADMAP.md**, **backlog-api/README.md**: Fase 12 atualizada para ~98%; inclusão de Response Compression (gzip/brotli) na descrição.

---

### Adicionado - Fase 14: Governança Comunitária e Sistema de Votação (2025-01-21)

#### Funcionalidades
- ✅ **Sistema de Interesses do Usuário**
  - Usuários podem definir interesses (tags/categorias)
  - Máximo 10 interesses por usuário
  - Interesses aparecem no perfil
  - Endpoints: `GET/POST/DELETE /api/v1/users/me/interests`

- ✅ **Sistema de Votação Comunitária**
  - Votações para decisões coletivas (5 tipos: ThemePrioritization, ModerationRule, TerritoryCharacterization, FeatureFlag, CommunityPolicy)
  - Controle de visibilidade (AllMembers, ResidentsOnly, CuratorsOnly)
  - Aplicação automática de resultados
  - Endpoints completos: criar, listar, votar, fechar, obter resultados

- ✅ **Moderação Dinâmica Comunitária**
  - Regras de moderação definidas pela comunidade via votações
  - Aplicação automática na criação de conteúdo (posts, items)
  - Tipos de regras: ContentType, ProhibitedWords, Behavior, MarketplacePolicy, EventPolicy
  - Regras podem ser criadas via votações ou diretamente por curadores

- ✅ **Feed Filtrado por Interesses**
  - Filtro opcional de feed por interesses do usuário
  - Feed cronológico completo permanece como padrão
  - Query parameter `filterByInterests` no endpoint de feed

- ✅ **Caracterização do Território**
  - Tags que descrevem o território
  - Podem ser definidas via votações
  - Aparecem nas respostas de território

- ✅ **Histórico de Participação no Perfil**
  - Histórico de votações participadas
  - Contribuições para moderação comunitária
  - Endpoint: `GET /api/v1/users/me/profile/governance`

#### Validações e Segurança
- ✅ Validators FluentValidation para todos os requests
- ✅ Validação de permissões (resident/curador conforme tipo de votação)
- ✅ Validação de visibilidade e elegibilidade para votar

#### Testes
- ✅ Testes unitários: `UserInterestServiceTests`, `VotingServiceTests`
- ✅ Testes de integração: `GovernanceIntegrationTests`
- ✅ Cobertura >85% para funcionalidades de governança

#### Documentação
- ✅ `docs/GOVERNANCE_SYSTEM.md` - Visão geral do sistema
- ✅ `docs/VOTING_SYSTEM.md` - Documentação detalhada do sistema de votação
- ✅ `docs/COMMUNITY_MODERATION.md` - Moderação comunitária

---

### Adicionado - Fase 12 (2026-01-21)

#### Funcionalidades
- ✅ **Sistema de Políticas de Termos e Critérios de Aceite**
  - Versionamento de termos de uso e políticas de privacidade
  - Aceite obrigatório por papel, capability ou system permission
  - Auditoria completa (IP, User Agent, versão aceita)
  - Integração com funcionalidades críticas (Posts, Events, Stores)
  - API completa com endpoints de consulta e aceite

- ✅ **Exportação de Dados (LGPD)**
  - Endpoint `GET /api/v1/users/me/export` para exportação de dados pessoais
  - Exportação em formato JSON com todos os dados do usuário
  - Endpoint `DELETE /api/v1/users/me` para exclusão de conta
  - Anonimização completa de dados pessoais identificáveis
  - Documentação de conformidade LGPD (`docs/LGPD_COMPLIANCE.md`)

- ✅ **Analytics e Métricas de Negócio**
  - Estatísticas por território (`GET /api/v1/analytics/territories/{id}/stats`)
  - Estatísticas da plataforma (`GET /api/v1/analytics/platform/stats`)
  - Estatísticas do marketplace (`GET /api/v1/analytics/marketplace/stats`)
  - Métricas: posts, eventos, membros, vendas, payouts

#### Performance e Otimizações
- ✅ **Compression HTTP**
  - Gzip e Brotli compression implementados
  - Configuração otimizada (CompressionLevel.Optimal)
  - MIME types configurados (JSON, XML, CSS, JS)

- ✅ **Otimização de Serialização JSON**
  - `WriteIndented = false` em produção (reduz tamanho de payload)
  - `DefaultIgnoreCondition = WhenWritingNull` (reduz payload)
  - CamelCase naming policy

- ✅ **Índices de Performance**
  - Migration `AddPerformanceIndexes` com índices compostos para:
    - Feed (territory, status, created_at)
    - Eventos (territory, starts_at, status)
    - Participações (user, event)
    - Notificações (user, read_at, created_at)
    - Marketplace (stores, items, checkouts)
    - Analytics (aceites de termos e políticas)

#### Testes
- ✅ **Testes de Performance**
  - SLAs definidos e validados para endpoints críticos
  - Testes de carga (LoadTests) - 10 clientes, 30 requisições
  - Testes de stress (StressTests) - carga pico, extrema, concorrente
  - Documentação completa (`docs/PERFORMANCE_TEST_RESULTS.md`)

- ✅ **Cobertura de Testes**
  - **716 testes passando, 0 falhando, 2 pulados** (100% dos executáveis)
  - Suite completa: unitários, integração, segurança, performance

#### CI/CD e Operação
- ✅ **CI/CD Pipeline**
  - Build e testes automatizados
  - Code coverage com Codecov
  - Security scan com Trivy
  - Build e push de Docker para GHCR
  - Documentação (`docs/CI_CD_PIPELINE.md`)

- ✅ **Documentação de Operação**
  - `docs/OPERATIONS_MANUAL.md` - Procedimentos completos de deploy, rollback, backup, monitoramento
  - `docs/INCIDENT_RESPONSE.md` - Plano de resposta a incidentes (P0-P3)
  - `docs/CI_CD_PIPELINE.md` - Documentação do pipeline
  - `docs/TROUBLESHOOTING.md` - Mantido e atualizado

#### Documentação
- ✅ **Avaliação e Resultados**
  - `docs/FASE12_AVALIACAO_IMPLEMENTACAO.md` - Avaliação completa da implementação
  - `docs/PLANO_ACAO_10_10_RESULTADOS.md` - Resultados do plano de ação
  - `docs/backlog-api/FASE12_STATUS.md` - Status atualizado (85% completo)

---

## [1.0.0] - 2026-01-21

### Resumo das Fases Implementadas

#### Fase 1: Segurança e Fundação Crítica ✅
- Autenticação JWT
- Rate limiting
- Health checks
- Logging estruturado (Serilog)
- OpenTelemetry (tracing e metrics)
- Prometheus metrics

#### Fase 2: Qualidade de Código ✅
- FluentValidation
- Result pattern
- Error handling centralizado
- Middleware de segurança

#### Fase 3: Performance e Escalabilidade ✅
- Concorrência otimista (RowVersion)
- Cache distribuído (Redis com fallback para IMemoryCache)
- Paginação
- Batch operations
- Connection pooling

#### Fase 4: Observabilidade ✅
- Serilog com Seq
- OpenTelemetry
- Prometheus
- Health checks detalhados
- Correlation ID

#### Fase 5: Segurança Avançada ✅
- 2FA (TOTP)
- Sanctions automáticas
- User blocking
- Audit logging

#### Fase 6: Sistema de Pagamentos ✅
- Integração com gateway de pagamento
- Checkout
- Transações financeiras
- Reconciliation records

#### Fase 7: Sistema de Payout ✅
- Seller transactions
- Territory payout config
- Platform fee config
- Seller balance

#### Fase 8: Infraestrutura de Mídia ✅
- Upload de mídias (imagens, vídeos, áudios)
- Validação de MIME types e tamanhos
- Media attachments
- Media service completo

#### Fase 9-11: Pendentes
- Perfil de Usuário Completo
- Mídias em Conteúdo
- Edição e Gestão

#### Fase 12: Otimizações Finais ✅ (85%)
- Sistema de Políticas ✅
- Exportação de Dados (LGPD) ✅
- Analytics e Métricas ✅
- Testes de Performance ✅
- Otimizações de Performance ⚠️ (60%)
- CI/CD Pipeline ✅
- Documentação de Operação ✅
- Documentação Final ⚠️ (50%)

---

## [0.9.0] - 2025-01

### Adicionado
- Sistema base de territórios
- Feed comunitário
- Sistema de mapas
- Sistema de eventos
- Marketplace básico
- Sistema de chat
- Notificações

---

**Última Atualização**: 2026-08-10
