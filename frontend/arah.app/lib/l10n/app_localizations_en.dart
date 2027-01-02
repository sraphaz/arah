// ignore: unused_import
import 'package:intl/intl.dart' as intl;
import 'app_localizations.dart';

// ignore_for_file: type=lint

/// The translations for English (`en`).
class AppLocalizationsEn extends AppLocalizations {
  AppLocalizationsEn([String locale = 'en']) : super(locale);

  @override
  String get appTitle => 'Arah';

  @override
  String get brandTagline => 'Territory first. Community first.';

  @override
  String get login => 'Log in';

  @override
  String get loginSubtitle => 'Sign in to your account';

  @override
  String get email => 'Email';

  @override
  String get emailHint => 'you@email.com';

  @override
  String get nameOptional => 'Name (optional)';

  @override
  String get informEmail => 'Enter your email';

  @override
  String get home => 'Home';

  @override
  String get explore => 'Explore';

  @override
  String get post => 'Post';

  @override
  String get notifications => 'Notifications';

  @override
  String get profile => 'Profile';

  @override
  String get chooseTerritory => 'Choose a territory to see the feed';

  @override
  String get territories => 'Territories';

  @override
  String get territoriesSubtitle =>
      'Tap a territory to see its feed or switch region.';

  @override
  String get noTerritoryAvailable => 'No territory available';

  @override
  String get onboardingTitle => 'Choose your territory';

  @override
  String get onboardingHeaderTitle => 'Enter the territory';

  @override
  String get onboardingDescription =>
      'To see the feed and join the community, choose a territory near you.';

  @override
  String get useMyLocation => 'Use my location';

  @override
  String get enableLocationHint => 'Enable location to see nearby territories.';

  @override
  String get noTerritoryInRegion => 'No territory registered near you yet.';

  @override
  String get registerMunicipalityTitle => 'Register your municipality';

  @override
  String get registerMunicipalityDescription =>
      'We use the official IBGE boundary to create your city territory so you can enter as a visitor.';

  @override
  String registerMunicipalityButton(String city) {
    return 'Register $city';
  }

  @override
  String get registerMunicipalityButtonGeneric => 'Register my municipality';

  @override
  String get registerMunicipalityLoading => 'Fetching official boundary...';

  @override
  String registerMunicipalitySuccess(String city) {
    return 'Territory $city is ready to select.';
  }

  @override
  String get registerMunicipalityFailed =>
      'Could not fetch IBGE boundary. Adjust the pin and draw your cell.';

  @override
  String get proposeTerritoryButton => 'Draw my cell';

  @override
  String get proposeTerritoryTitle => 'Propose territory';

  @override
  String get proposeTerritoryDescription =>
      'Adjust the pin on the map, confirm city and state, and draw the boundary. A curator will validate before activation; you get provisional visitor access.';

  @override
  String get proposeTerritoryTapPin =>
      'Tap the map to adjust the territory center.';

  @override
  String get proposeTerritoryTapPolygon =>
      'Tap the map to add polygon vertices (minimum 3).';

  @override
  String get proposeTerritoryCity => 'City';

  @override
  String get proposeTerritoryState => 'State';

  @override
  String get proposeTerritoryNameOptional => 'Cell name (optional)';

  @override
  String get proposeTerritoryPolygonMode => 'Draw polygon';

  @override
  String get proposeTerritoryPolygonModeHint =>
      'Off: uses a circle with adjustable radius.';

  @override
  String proposeTerritoryRadiusLabel(String km) {
    return 'Radius: $km km';
  }

  @override
  String get proposeTerritoryClearPolygon => 'Clear polygon';

  @override
  String get proposeTerritorySubmit => 'Submit proposal';

  @override
  String get proposeTerritorySubmitting => 'Submitting proposal...';

  @override
  String proposeTerritorySuccess(String name) {
    return 'Proposal submitted: $name. Provisional access until validation.';
  }

  @override
  String get proposeTerritoryCityStateRequired =>
      'Enter city and state (2 letters).';

  @override
  String get proposeTerritoryPolygonMinPoints =>
      'The polygon needs at least 3 points.';

  @override
  String get territoryPendingBadge => 'Awaiting curator';

  @override
  String get onboardingPendingTerritoryHint =>
      'This territory is under validation. You can enter provisionally as a visitor.';

  @override
  String get onboardingNearbyTitle => 'Near you';

  @override
  String get onboardingAllTerritoriesTitle => 'All territories';

  @override
  String get onboardingOrChooseFromList =>
      'Or choose a territory from the list below';

  @override
  String get onboardingLocationEnabled => 'Location enabled';

  @override
  String get onboardingLocationPrivacy =>
      'Your location is private and not visible to other users.';

  @override
  String get onboardingAllowLocationToCenter =>
      'Allow location to center the map and see nearby territories.';

  @override
  String onboardingContinueWith(Object name) {
    return 'Continue with $name';
  }

  @override
  String onboardingDistanceKm(Object distance) {
    return '$distance km away';
  }

  @override
  String get onboardingVisitorOnContinue =>
      'When you continue, you will enter as a visitor in this territory and will be able to see the feed.';

  @override
  String get onboardingGettingLocation => 'Getting location...';

  @override
  String get onboardingLoadingTerritories => 'Loading territories...';

  @override
  String get tryAgain => 'Try again';

  @override
  String get noPostsHere => 'No posts in this region';

  @override
  String get beFirstToPost => 'Be the first to post here.';

  @override
  String get loadMore => 'Load more';

  @override
  String get editProfile => 'Edit profile';

  @override
  String get myTerritory => 'My territory';

  @override
  String get logout => 'Log out';

  @override
  String get save => 'Save';

  @override
  String get name => 'Name';

  @override
  String get bioOptional => 'Bio (optional)';

  @override
  String get profileUpdated => 'Profile updated';

  @override
  String get nameRequired => 'Name is required';

  @override
  String get createPost => 'Post';

  @override
  String get postCreated => 'Post created successfully.';

  @override
  String get title => 'Title';

  @override
  String get titleHint => 'Give your post a title';

  @override
  String get content => 'Content';

  @override
  String get contentHint => 'What do you want to share?';

  @override
  String get type => 'Type';

  @override
  String get visibility => 'Visibility';

  @override
  String get general => 'General';

  @override
  String get alert => 'Alert';

  @override
  String get public => 'Public';

  @override
  String get residentsOnly => 'Residents only';

  @override
  String get informTitle => 'Enter the title.';

  @override
  String get informContent => 'Enter the content.';

  @override
  String get noTerritorySelected => 'No territory selected';

  @override
  String get chooseTerritoryInExplore =>
      'Tap Explore, choose a territory, and come back here to post.';

  @override
  String get comingSoon => 'Coming soon';

  @override
  String get errorLoad => 'Error loading.';

  @override
  String get sessionExpired => 'Session expired. Please log in again.';

  @override
  String get enterToAccess =>
      'Sign in to access profile, post, and notifications.';

  @override
  String get map => 'Map';

  @override
  String get mapFilterAll => 'All';

  @override
  String get mapFilterWaterBodies => 'Water bodies';

  @override
  String get viewOnMap => 'View on map';

  @override
  String get mapEntity => 'Place / map point';

  @override
  String get mapPost => 'Post';

  @override
  String get mapEvent => 'Event';

  @override
  String get mapAsset => 'Media / asset';

  @override
  String get mapAlert => 'Alert';

  @override
  String get mapPin => 'Map pin';

  @override
  String get noNotifications => 'No notifications';

  @override
  String get events => 'Events';

  @override
  String get noEvents => 'No events in this territory';

  @override
  String get eventInterested => 'I\'m interested';

  @override
  String get eventConfirm => 'Confirm attendance';

  @override
  String get eventConfirmed => 'Attendance confirmed';

  @override
  String get myInterests => 'My interests';

  @override
  String get myInterestsHint => 'Interests help personalize your feed.';

  @override
  String get interestTag => 'Interest';

  @override
  String get interestAdded => 'Interest added';

  @override
  String get interestRemoved => 'Interest removed';

  @override
  String get notificationPreferences => 'Notification preferences';

  @override
  String get notifPosts => 'Posts';

  @override
  String get notifComments => 'Comments';

  @override
  String get notifEvents => 'Events';

  @override
  String get notifAlerts => 'Alerts';

  @override
  String get filterByInterests => 'By interests';

  @override
  String get inTerritory => 'In';

  @override
  String get loginWithGoogle => 'Sign in with Google';

  @override
  String get loginWithEmail => 'Sign in with email';

  @override
  String get loginEyebrow => 'TERRITORY-FIRST';

  @override
  String get loginLead =>
      'Your community\'s life, organized by territory. Connect with the people nearby.';

  @override
  String get noAccountYet => 'Don\'t have an account?';

  @override
  String get createAccount => 'Create account';

  @override
  String get loginOr => 'or';

  @override
  String get continueButton => 'Continue';

  @override
  String get password => 'Password';

  @override
  String get passwordHint => 'Enter your password';

  @override
  String get enterPassword => 'Enter your password to sign in';

  @override
  String get signUp => 'Create account';

  @override
  String get signUpAgreeLead => 'By creating an account, you agree to:';

  @override
  String get signUpSubtitle => 'Fill in your details to create an account';

  @override
  String get confirmPassword => 'Confirm password';

  @override
  String get confirmPasswordHint => 'Repeat password';

  @override
  String get displayName => 'Name';

  @override
  String get displayNameHint => 'What should we call you';

  @override
  String get back => 'Back';

  @override
  String get accountCreated => 'Account created. Welcome!';

  @override
  String get passwordMinLength => 'At least 6 characters';

  @override
  String get passwordsDontMatch => 'Passwords do not match';

  @override
  String get chooseTerritoryFirst => 'Choose a territory first.';

  @override
  String get cancel => 'Cancel';

  @override
  String get create => 'Create';

  @override
  String get send => 'Send';

  @override
  String get delete => 'Delete';

  @override
  String get deletePost => 'Delete post';

  @override
  String get deletePostConfirm => 'This action cannot be undone.';

  @override
  String get marketplace => 'Marketplace';

  @override
  String get chat => 'Chat';

  @override
  String get alertsTitle => 'Alerts';

  @override
  String get moderation => 'Moderation';

  @override
  String get assetsTitle => 'Territory resources';

  @override
  String get membership => 'Your membership';

  @override
  String get subscriptions => 'Subscriptions';

  @override
  String get purchasesTitle => 'My purchases';

  @override
  String get purchasesEmpty => 'You haven\'t bought anything in the app yet.';

  @override
  String get purchasesLoadError => 'Couldn\'t load your purchases.';

  @override
  String get purchaseReceivedButton => 'I got my order';

  @override
  String get purchaseReceivedHint => 'Confirm when it arrives. If you don\'t, the order counts as received after the complaint window.';

  @override
  String get purchaseReceivedDone => 'Received';

  @override
  String get purchaseReceivedThanks => 'Thanks! The store gets paid in the next payout.';

  @override
  String get purchaseReceivedError => 'Couldn\'t confirm right now.';

  @override
  String get purchaseStoreFallback => 'Market store';

  @override
  String get connections => 'Connections';

  @override
  String get add => 'Add';

  @override
  String get newGroup => 'New group';

  @override
  String get newAsset => 'New asset';

  @override
  String get newWaterBody => 'Care for the river / spring';

  @override
  String get assetCreateHint =>
      'Register a territory resource (infrastructure, cultural, etc.).';

  @override
  String get waterBodyCreateHint =>
      'Suggest a water body for the community to care for — never for sale.';

  @override
  String get assetKindGeneric => 'Asset';

  @override
  String get assetKindWaterBody => 'Water';

  @override
  String get waterBodyName => 'Water body name';

  @override
  String get waterBodySubtype => 'Kind';

  @override
  String get waterBodyRiver => 'River';

  @override
  String get waterBodyStream => 'Stream';

  @override
  String get waterBodySpring => 'Spring';

  @override
  String get waterBodyWaterfall => 'Waterfall';

  @override
  String get waterBodyWell => 'Well';

  @override
  String get waterBodyPotableWater => 'Potable water';

  @override
  String get waterBodySuggested => 'Water body suggested. Awaiting curation.';

  @override
  String get waterBodyApproved => 'Water body registration approved.';

  @override
  String get waterBodyRejected => 'Water body registration rejected.';

  @override
  String get validateWaterBody => 'Confirm water body';

  @override
  String get approveWaterBodyCurator => 'Validate river / spring registration';

  @override
  String get rejectWaterBodyCurator => 'Reject water registration';

  @override
  String get noAssetsOrWaterBodies =>
      'Suggest a spring, a trail or another shared resource for the territory to care for.';

  @override
  String get assetStatusSuggested => 'Suggested';

  @override
  String get assetStatusActive => 'Active';

  @override
  String get assetStatusArchived => 'Archived';

  @override
  String get assetStatusRejected => 'Rejected';

  @override
  String mapWaterBodyPin(String kind) {
    return 'Water body · $kind';
  }

  @override
  String get assetName => 'Name';

  @override
  String get assetType => 'Type';

  @override
  String get validate => 'Validate';

  @override
  String get archive => 'Archive';

  @override
  String get approveCurator => 'Approve (curator)';

  @override
  String get rejectCurator => 'Reject (curator)';

  @override
  String get noAssetsRegistered => 'No resources registered.';

  @override
  String get noItemsFound => 'No items found.';

  @override
  String get noQueueItems => 'No items in this queue.';

  @override
  String get noAlertsActive => 'No active alerts';

  @override
  String get noAlertsActiveHint => 'When there is heavy rain, a water outage or another risk in the territory, the warning shows up here. Saw something? Tap Report alert.';

  @override
  String get noEventsHint => 'Clean-up, fair, community talk: tap New event to invite your neighbours.';

  @override
  String get reportAlert => 'Report alert';

  @override
  String get chooseTerritoryForAlerts => 'Choose a territory to see alerts.';

  @override
  String get pending => 'Pending';

  @override
  String get connect => 'Connect';

  @override
  String get searchPeople => 'Search people';

  @override
  String statusLabel(String status) {
    return 'Status: $status';
  }
  @override
  String get statusWordActive => 'Active';

  @override
  String get statusWordPending => 'Pending';

  @override
  String get statusWordCanceled => 'Canceled';

  @override
  String get statusWordExpired => 'Expired';

  @override
  String get statusWordPaused => 'Paused';

  @override
  String get statusWordInactive => 'Inactive';

  @override
  String get statusWordPastDue => 'Payment overdue';

  @override
  String get statusWordSuspended => 'Suspended';

  @override
  String get statusWordClosed => 'Closed';

  @override
  String get statusWordOpen => 'Open';

  @override
  String get statusWordArchived => 'Archived';

  @override
  String get statusWordUnpaid => 'Unpaid';

  @override
  String get statusWordTrialing => 'In trial';

  @override
  String checkoutWithCount(int count) {
    return 'Checkout ($count)';
  }

  @override
  String get myStore => 'My store';

  @override
  String get itemsTab => 'Items';

  @override
  String get availablePlans => 'Available plans';

  @override
  String get mySubscription => 'My subscription';

  @override
  String get subscribe => 'Subscribe';

  @override
  String get cancelSubscription => 'Cancel';

  @override
  String get yourRole => 'Your role';

  @override
  String verificationLabel(String value) {
    return 'Verification: $value';
  }

  @override
  String get requestResidency => 'Request residency';

  @override
  String get verifyByLocation => 'Verify by location';

  @override
  String get channelsTab => 'Channels';

  @override
  String get groupsTab => 'Groups';

  @override
  String get groupName => 'Group name';

  @override
  String get openStreetMapAttribution => 'OpenStreetMap contributors';

  @override
  String priceLabel(String currency, String amount) {
    return '$currency $amount';
  }

  @override
  String storeAndPrice(String store, String price) {
    return '$store · $price';
  }

  @override
  String conversationMeta(String kind, String status) {
    return '$kind · $status';
  }

  @override
  String get noCommentsYet => 'No comments yet.';

  @override
  String get commentHint => 'Write a comment';

  @override
  String get errorLoadComments => 'Could not load comments.';

  @override
  String get errorComment => 'Error posting comment.';

  @override
  String get groupCreated => 'Group created.';

  @override
  String get errorCreateGroup => 'Error creating group.';

  @override
  String get errorLoadConversations => 'Error loading conversations.';

  @override
  String get noChannelsAvailable => 'No channels available.';

  @override
  String get noGroupsYet => 'No groups yet. Tap + to create one.';

  @override
  String get conversation => 'Conversation';

  @override
  String get messageHint => 'Message';

  @override
  String get errorSendMessage => 'Error sending message.';

  @override
  String get searchTab => 'Search';

  @override
  String get searchItemsHint => 'Search items';

  @override
  String get orderSent => 'Order sent.';

  @override
  String get errorCheckout => 'Checkout error.';

  @override
  String get errorSearchItems => 'Error searching items.';

  @override
  String get addedToCart => 'Added to cart.';

  @override
  String get errorAddToCart => 'Error adding to cart.';

  @override
  String get createMyStore => 'Create my store';

  @override
  String get updateStore => 'Update store';

  @override
  String get storeNameLabel => 'Store name';

  @override
  String get descriptionLabel => 'Description';

  @override
  String get informStoreName => 'Enter the store name.';

  @override
  String get storeCreated => 'Store created.';

  @override
  String get storeUpdated => 'Store updated.';

  @override
  String get errorSaveStore => 'Error saving store.';

  @override
  String get createStore => 'Create store';

  @override
  String get saveChanges => 'Save changes';

  @override
  String get requestSent => 'Request sent.';

  @override
  String get errorSendRequest => 'Error sending request.';

  @override
  String get errorLoadConnections => 'Could not load connections.';

  @override
  String get noConnectionsYet => 'Tap Add to find people from the territory.';

  @override
  String get errorLoadSuggestions => 'Error loading suggestions.';

  @override
  String get errorSearch => 'Search error.';

  @override
  String get searchMinCharsHint =>
      'Type at least 2 characters or see suggestions above.';

  @override
  String get connectionRequestIncoming => 'Incoming request';

  @override
  String get connectionRequestOutgoing => 'Outgoing request';

  @override
  String get activeConnection => 'Active connection';

  @override
  String get connectionsReceivedSection => 'Requests received';

  @override
  String get connectionsSentSection => 'Requests sent';

  @override
  String get connectionsFriendsSection => 'Your connections';

  @override
  String get connectionIncomingSubtitle => 'Wants to connect with you';

  @override
  String get connectionSentSubtitle => 'Waiting for a reply';

  @override
  String get connectionAccept => 'Accept';

  @override
  String get connectionDecline => 'Decline';

  @override
  String get connectionCancelRequest => 'Cancel request';

  @override
  String get connectionRemove => 'Remove connection';

  @override
  String get connectionKeep => 'Keep';

  @override
  String get connectionCancelled => 'Request cancelled.';

  @override
  String get connectionRemoved => 'Connection removed.';

  @override
  String connectionSince(String value) {
    return 'Connected since $value';
  }
  @override
  String connectionCancelConfirm(String value) {
    return 'Cancel your connection request to $value?';
  }
  @override
  String connectionRemoveConfirm(String value) {
    return 'Remove your connection with $value? You can connect again later.';
  }

  @override
  String get errorAccept => 'Error accepting.';

  @override
  String get errorReject => 'Error rejecting.';

  @override
  String get errorRemove => 'Error removing.';

  @override
  String get assetCreated => 'Asset created.';

  @override
  String get errorCreateAsset => 'Error creating asset.';

  @override
  String get errorLoadAssets => 'Error loading assets.';

  @override
  String validationRegistered(String percent) {
    return 'Validation recorded ($percent% of community).';
  }

  @override
  String get assetArchived => 'Asset archived.';

  @override
  String get assetApproved => 'Asset approved.';

  @override
  String get assetRejected => 'Asset rejected.';

  @override
  String get errorCompleteAction => 'Could not complete the action.';

  @override
  String assetValidationsMeta(int count, String percent) {
    return '$count validations ($percent%)';
  }

  @override
  String get alertCreated => 'Alert created.';

  @override
  String get errorCreateAlert => 'Error creating alert.';

  @override
  String get errorLoadAlerts => 'Could not load alerts.';

  @override
  String get alertsRequireResidency => 'Notices from neighbors are shown to confirmed residents.';

  @override
  String get filterAll => 'All';

  @override
  String get postDefaultTitle => 'Post';

  @override
  String get chooseTerritoryBeforePost => 'Choose a territory before posting.';

  @override
  String get addImage => 'Add image';

  @override
  String get changeImage => 'Change image';

  @override
  String get moderationQueueTab => 'Queue';

  @override
  String get moderationCasesTab => 'Cases';

  @override
  String get moderationEvidencesTab => 'Evidence';

  @override
  String get moderationEmptyDescription =>
      'When there are items to curate, they will show up here.';

  @override
  String get moderationCaseTypeLabel => 'Moderation case';

  @override
  String get residencyVerificationTypeLabel => 'Residency verification';

  @override
  String get moderationStatusPending => 'Pending';

  @override
  String get moderationStatusApproved => 'Approved';

  @override
  String get moderationStatusRejected => 'Rejected';

  @override
  String get noPermissionOrError => 'No permission or error loading.';

  @override
  String get downloadEvidenceTooltip => 'Download evidence';

  @override
  String get approveTooltip => 'Approve';

  @override
  String get rejectTooltip => 'Reject';

  @override
  String get decisionRegistered => 'Decision recorded.';

  @override
  String get errorDecideItem => 'Error deciding item.';

  @override
  String evidenceDownloaded(int size) {
    return 'Evidence downloaded ($size bytes).';
  }

  @override
  String get errorDownloadEvidence => 'Error downloading evidence.';

  @override
  String get errorLoadMembership => 'Error loading membership.';

  @override
  String get enableLocationFirst => 'Enable location first.';

  @override
  String get residencyVerifiedByGeo => 'Residency verified by location.';

  @override
  String get errorResidencyVerification => 'Verification error.';

  @override
  String get alreadyResident => 'You are already a resident in this territory.';

  @override
  String get errorLoadPlans => 'Error loading plans.';

  @override
  String get subscriptionCancelled => 'Subscription cancelled.';

  @override
  String get errorCancelSubscription => 'Error cancelling.';

  @override
  String get subscriptionActivated => 'Subscription activated.';

  @override
  String get errorSubscribe => 'Error subscribing.';

  @override
  String get errorRequestResidency => 'Error requesting residency.';

  @override
  String get errorUploadProof =>
      'Could not upload the proof photo. Please try again.';

  @override
  String get moderationEvidenceSuffix => 'evidence';

  @override
  String get darkMode => 'Dark mode';

  @override
  String get useSystemTheme => 'Use system theme';

  @override
  String get viewDetails => 'View details';

  @override
  String get createFirstPost => 'Create first post';

  @override
  String get appearance => 'Appearance';

  @override
  String get governance => 'Votes';

  @override
  String get governanceSubtitle => 'Collective decisions of the territory.';

  @override
  String get chooseTerritoryForGovernance =>
      'Choose a territory to see the votings.';

  @override
  String get noVotings => 'No votings right now.';

  @override
  String get errorLoadVotings => 'Error loading votings.';

  @override
  String get createVoting => 'New voting';

  @override
  String get filterAllVotings => 'All';

  @override
  String get filterOpenVotings => 'Open';

  @override
  String get filterClosedVotings => 'Closed';

  @override
  String get voteAction => 'Vote';

  @override
  String get voteRegistered => 'Vote recorded.';

  @override
  String get errorVote => 'Error recording vote.';

  @override
  String get alreadyVoted => 'You already voted.';

  @override
  String get viewResults => 'View results';

  @override
  String get closeVoting => 'Close voting';

  @override
  String get votingClosedMsg => 'Voting closed.';

  @override
  String get errorCloseVoting => 'Error closing voting.';

  @override
  String get votingCreated => 'Voting created.';

  @override
  String get errorCreateVoting => 'Error creating voting.';

  @override
  String get votingTitleLabel => 'Voting title';

  @override
  String get votingDescriptionLabel => 'Description';

  @override
  String get votingTypeLabel => 'Type';

  @override
  String get votingVisibilityLabel => 'Who can vote';

  @override
  String get votingOptionsLabel => 'Options';

  @override
  String get optionLabel => 'Option';

  @override
  String get addOption => 'Add option';

  @override
  String get removeOption => 'Remove option';

  @override
  String get votingNeedsTwoOptions => 'Provide at least 2 options.';

  @override
  String get requiredField => 'Required field.';

  @override
  String totalVotesLabel(int count) {
    return '$count votes';
  }

  @override
  String get statusOpen => 'Open';

  @override
  String get statusClosed => 'Closed';

  @override
  String get statusCancelled => 'Cancelled';

  @override
  String get votingTypeThemePrioritization => 'Theme prioritization';

  @override
  String get votingTypeModerationRule => 'Moderation rule';

  @override
  String get votingTypeFeatureFlag => 'Feature flag';

  @override
  String get votingTypeTerritoryCharacterization =>
      'Territory characterization';

  @override
  String get votingTypeCommunityPolicy => 'Community policy';

  @override
  String get votingVisibilityAllMembers => 'All members';

  @override
  String get votingVisibilityResidentsOnly => 'Residents only';

  @override
  String get votingVisibilityCuratorsOnly => 'Curators only';

  @override
  String get createEvent => 'New event';

  @override
  String get eventTitleLabel => 'Event title';

  @override
  String get eventDescriptionLabel => 'Description';

  @override
  String get eventStartLabel => 'Start';

  @override
  String get eventEndLabel => 'End (optional)';

  @override
  String get eventLocationLabel => 'Location (optional)';

  @override
  String get selectDateTime => 'Select date and time';

  @override
  String get eventCreated => 'Event created.';

  @override
  String get errorCreateEvent => 'Error creating event.';

  @override
  String get eventStartRequired => 'Set the start date and time.';

  @override
  String get eventEndBeforeStart => 'End must be after start.';

  @override
  String get close => 'Close';

  @override
  String get searchTerritoriesHint => 'Search territory by name or city';

  @override
  String get noSearchResults => 'No territory found for the search.';

  @override
  String get clear => 'Clear';

  @override
  String get onboardingSearchTitle => 'Search territory';

  @override
  String get postDetailTitle => 'Post';

  @override
  String get feedTypeTip => 'Tip';

  @override
  String get postNotFound => 'Post not found.';

  @override
  String get services => 'Services';

  @override
  String get servicesHubSubtitle => 'Everything life in the territory needs — local economy, services, decisions, and care for the place.';

  @override
  String get servicesCategoryEconomy => 'Local economy';

  @override
  String get servicesCategoryTerritoryServices => 'Territory services';

  @override
  String get servicesCategoryGovernance => 'Decisions';

  @override
  String get servicesCategoryLife => 'Life in the territory';

  @override
  String get servicesCategoryTools => 'Territory tools';

  @override
  String get statusLive => 'Live';

  @override
  String get statusSoon => 'Coming soon';

  @override
  String get serviceGroupBuy => 'Group buy';

  @override
  String get serviceHosting => 'Hosting';

  @override
  String get serviceDemands => 'Demands';

  @override
  String get serviceTrades => 'Trades';

  @override
  String get serviceDeliveries => 'Deliveries';

  @override
  String get serviceWallet => 'Wallet';

  @override
  String get serviceBabysitters => 'Babysitters';

  @override
  String get serviceWellness => 'Wellness';

  @override
  String get serviceRentals => 'Rentals';

  @override
  String get serviceDigitalHub => 'Digital hub';

  @override
  String get serviceTerritoryHealth => 'Territory health';

  @override
  String get serviceMetrics => 'Metrics';

  @override
  String get serviceSeeds => 'Seed bank';

  @override
  String get serviceLearning => 'Learning';

  @override
  String get serviceAiAssistant => 'AI assistant';

  @override
  String get serviceAchievements => 'Achievements';

  @override
  String get visitorBannerTitle => 'You are visiting as a guest';

  @override
  String visitorBannerTitleWithTerritory(String territoryName) {
    return 'You are visiting $territoryName';
  }

  @override
  String get visitorBannerSubtitle => 'Confirm residency to vote and see everything.';

  @override
  String get visitorBannerCta =>
      'Confirm residency to vote and see resident-only content';

  @override
  String get territoryMembershipHint =>
      'You participate as a resident or visitor.';

  @override
  String get visitor => 'Visitor';

  @override
  String get resident => 'Resident';

  @override
  String get curator => 'Curator';

  @override
  String get profileTools => 'Tools';

  @override
  String get profileStatPosts => 'Posts';

  @override
  String get profileStatConnections => 'Connections';

  @override
  String get profileStatInterests => 'Interests';

  @override
  String get profileStatRole => 'Role';

  @override
  String get profileStatPresence => 'Presence';

  @override
  String get profileStatUnavailable => '—';

  @override
  String get residencyJourneyTitle => 'Confirm residency';

  @override
  String residencyJourneyBecomeResident(String territory) {
    return 'Become a resident of $territory';
  }

  @override
  String get residencyJourneyPresenceSubtitle =>
      'Residents access restricted content, vote, and take part in local governance.';

  @override
  String get residencyJourneyPresenceTitle => 'Presence in the territory';

  @override
  String get residencyJourneyPresenceHint => 'Confirmed by GPS · private';

  @override
  String get residencyJourneyProofTitle => 'Send proof of residency';

  @override
  String get residencyJourneyProofSubtitle =>
      'Utility bill, lease, or association letter. Describe it and optionally attach a photo.';

  @override
  String get residencyJourneyMessageLabel => 'Message / proof';

  @override
  String get residencyJourneyMessageHint =>
      'E.g. Electricity bill in my name, Palm Street 120';

  @override
  String get residencyJourneyAttachProof => 'Attach proof photo';

  @override
  String get residencyJourneyChangeProof => 'Change photo';

  @override
  String get residencyJourneyRemoveProof => 'Remove photo';

  @override
  String get residencyJourneyProofAttached => 'Proof attached';

  @override
  String get residencyJourneyProofOptional => 'Optional';

  @override
  String get residencyJourneyReviewTitle => 'Review';

  @override
  String get residencyJourneyReviewTerritory => 'Territory';

  @override
  String get residencyJourneyReviewPresence => 'GPS presence';

  @override
  String get residencyJourneyReviewPresenceValue => 'Confirmed';

  @override
  String get residencyJourneyReviewMessage => 'Proof';

  @override
  String get residencyJourneyReviewMessageEmpty => 'No message';

  @override
  String get residencyJourneyReviewProofPhoto => 'Photo';

  @override
  String get residencyJourneyReviewProofPhotoAttached => 'Attached';

  @override
  String get residencyJourneyReviewProofPhotoNone => 'Not attached';

  @override
  String get residencyJourneyReviewAnalysis => 'Review';

  @override
  String get residencyJourneyReviewAnalysisValue => 'Local curation';

  @override
  String get residencyJourneySendRequest => 'Submit request';

  @override
  String get residencyJourneyUnderstood => 'Got it';

  @override
  String get residencyJourneySuccessTitle => 'Request sent!';

  @override
  String get residencyJourneySuccessMessage =>
      'Territory curators will review your proof. You will be notified once residency is confirmed.';

  @override
  String get checkoutJourneyTitle => 'Checkout';

  @override
  String get checkoutBagTitle => 'Your bag';

  @override
  String get checkoutEmptyCart =>
      'Your bag is empty. Go back to Marketplace to add items.';

  @override
  String get checkoutEmptyCartTitle => 'Your bag is empty';

  @override
  String get checkoutBackToMarket => 'Go to the market';

  @override
  String get checkoutQuantity => 'Quantity';

  @override
  String get checkoutFulfillmentTitle => 'Fulfillment';

  @override
  String get checkoutFulfillmentSubtitle =>
      'Choose pickup in the territory or delivery arranged with the store.';

  @override
  String get checkoutFulfillmentPickup => 'Pickup';

  @override
  String get checkoutFulfillmentPickupHint =>
      'Arrange place and time with the store.';

  @override
  String get checkoutFulfillmentDelivery => 'Delivery';

  @override
  String get checkoutFulfillmentDeliveryHint =>
      'Arranged locally (no automatic shipping).';

  @override
  String get checkoutReviewTitle => 'Review and pay';

  @override
  String get checkoutItemsCount => 'Items';

  @override
  String get checkoutPaymentMethod => 'Payment';

  @override
  String get checkoutPayPix => 'Pay with PIX';

  @override
  String get checkoutPixHint =>
      'We generate a PIX code for you to copy and pay in your bank app.';

  @override
  String get checkoutSuccessTitle => 'PIX ready';

  @override
  String get checkoutSuccessMessage =>
      'Copy the code, pay in your bank app, then tap «I already paid».';

  @override
  String get checkoutDone => 'Done';

  @override
  String get pixPayBanner => 'PIX code (copy and paste)';

  @override
  String get pixCopyCode => 'Copy code';

  @override
  String get pixCodeCopied => 'PIX code copied';

  @override
  String get pixCodeUnavailable => 'Code unavailable. Try again in a moment.';

  @override
  String get pixAlreadyPaid => 'I already paid';

  @override
  String get pixPaymentConfirmed => 'Payment confirmed';

  @override
  String get pixPaymentPendingHint =>
      'Payment not confirmed yet. If you already paid, wait a few seconds and try again.';

  @override
  String get openStoreEmptyTitle => 'You don\'t have a store yet';

  @override
  String get openStoreEmptyDescription =>
      'Create your store in the territory to list items and receive payments.';

  @override
  String get storePaymentsTitle => 'Payments';

  @override
  String get storePaymentsEnabled => 'Accept payments';

  @override
  String get storePaymentsEnabledHint =>
      'Customers can pay this store\'s orders via PIX.';

  @override
  String get storePaymentsDisabledHint =>
      'Payments off — turn on to receive via PIX.';

  @override
  String get storePixKeyLabel => 'PIX key';

  @override
  String get storePixKeyHint =>
      'The store PIX key is configured in the territory payment gateway. Here you only enable or disable accepting payments.';

  @override
  String get sellerBalanceTitle => 'Your balance';

  @override
  String get sellerBalanceHint =>
      'Territory amounts after confirmed sales. Payouts are processed by the territory.';

  @override
  String get sellerBalanceLoadError => 'Could not load balance.';

  @override
  String get sellerBalancePending => 'Pending';

  @override
  String get sellerBalanceReady => 'Ready for payout';

  @override
  String get sellerBalancePaid => 'Paid out';

  @override
  String get myProductsTitle => 'My products';

  @override
  String get myProductsEmpty =>
      'No products yet. Tap Add to create the first one.';

  @override
  String get addProduct => 'Add';

  @override
  String get addProductTitle => 'New product';

  @override
  String get editProductTitle => 'Edit product';

  @override
  String get addProductDetailsTitle => 'Details';

  @override
  String get addProductDescriptionTitle => 'Description';

  @override
  String get addProductPhotoDescriptionTitle => 'Photo and description';

  @override
  String get addProductDescriptionHint =>
      'Describe what it is, how to use it, and local conditions.';

  @override
  String get addProductReviewTitle => 'Review';

  @override
  String get addProductPhoto => 'Add photo';

  @override
  String get changeProductPhoto => 'Change photo';

  @override
  String get removeProductPhoto => 'Remove photo';

  @override
  String get addProductPhotoHint => 'Tap to choose a photo from the gallery';

  @override
  String get addProductPhotoOptionalHint =>
      'Optional — products with photos sell better';

  @override
  String get productPhotoLabel => 'Photo';

  @override
  String get productPhotoAttached => 'Attached';

  @override
  String get productPhotoNone => 'No photo';

  @override
  String get productTitleLabel => 'Product name';

  @override
  String get productCategoryLabel => 'Category';

  @override
  String get productPricingType => 'Pricing';

  @override
  String get productPriceLabel => 'Amount';

  @override
  String get pricingFixed => 'Fixed';

  @override
  String get pricingNegotiable => 'Negotiable';

  @override
  String get pricingFree => 'Free';

  @override
  String get publishProduct => 'Publish';

  @override
  String get productCreated => 'Product published';

  @override
  String get productUpdated => 'Product updated';

  @override
  String get productArchived => 'Product archived';

  @override
  String get archiveProduct => 'Archive product';

  @override
  String get archiveProductConfirm =>
      'The product will no longer appear in Marketplace. You can create another later.';

  @override
  String get errorSaveProduct => 'Could not save product.';

  @override
  String get errorUploadProductPhoto =>
      'Could not upload the photo. Please try again.';

  @override
  String get comingSoonJourneyTitle => 'Coming soon';

  @override
  String get comingSoonVisionTitle => 'On the territory horizon';

  @override
  String comingSoonVisionMessage(String service) {
    return '$service will be part of local life — we are designing it carefully.';
  }

  @override
  String get comingSoonNotifyTitle => 'Follow along';

  @override
  String get comingSoonNotifyMessage =>
      'When it goes live, you will find it here in the Services hub. No rush — collective care first.';

  @override
  String get comingSoonUnderstood => 'Got it';

  @override
  String get topBarTerritoryLabel => 'Territory';

  @override
  String get feedFilterNotices => 'Notices';

  @override
  String get feedFilterNeighborhood => 'Neighborhood';

  @override
  String get feedPinnedByCouncil => 'Pinned by the council';

  @override
  String feedSeenAll(String name) {
    return 'You\'re all caught up in $name';
  }

  @override
  String feedSeenAllWithMembers(String name, String members) {
    return 'You\'re all caught up in $name · $members residents';
  }

  @override
  String territoryResidentsCount(String count) {
    return '$count residents';
  }

  @override
  String onboardingCoordsPrivate(String coords) {
    return '$coords · private';
  }

  @override
  String get postActionLike => 'Like';

  @override
  String get postActionComment => 'Comment';

  @override
  String get postActionShare => 'Share';

  @override
  String get comingSoonFallbackService => 'This service';

  @override
  String get assetsEmptyTitle => 'No resources yet';

  @override
  String get connectionsEmptyTitle => 'No connections yet';

  @override
  String get chatKindChannel => 'Territory channel';

  @override
  String get chatKindGroup => 'Group';

  @override
  String get chatKindDirect => 'Direct message';

  @override
  String get chatStatusArchived => 'Archived';

  @override
  String get happeningIn => 'Happening in ';

  @override
  String get eventParticipate => 'Join';

  @override
  String eventGoing(String count) {
    return '$count going';
  }

  @override
  String get servicesHubTitle => 'Territory services';

  @override
  String get exploreMapTitle => 'Territory map';

  @override
  String get exploreMapSubtitle => 'Places, trails, springs and viewpoints';

  @override
  String exploreToolsOf(String territory) {
    return '${territory} tools';
  }

  @override
  String get exploreSwitchTerritory => 'Switch territory';

  @override
  String get exploreSwitchHint => 'Tap a territory to see its feed or switch communities.';

  @override
  String get badgeNew => 'New';

  @override
  String get postingIn => 'Posting in ';

  @override
  String get postMedia => 'Media';

  @override
  String get composerChoosePhotos => 'Choose photos';

  @override
  String composerMediaHint(String max) {
    return 'Choose up to $max photos. The first one is the cover and sets the post\'s shape.';
  }

  @override
  String get composerReorderHint => 'Drag to change the order. The first photo is the cover.';

  @override
  String get composerAddMore => 'Add';

  @override
  String get composerAspect => 'Shape';

  @override
  String composerTooMany(String max) {
    return 'Up to $max photos per post: some were left out.';
  }

  @override
  String composerUnreadablePhotos(String count) {
    return '$count photo(s) could not be opened (unsupported format, such as HEIC). Pick others.';
  }

  @override
  String composerUploading(String progress) {
    return 'Uploading photos ($progress)…';
  }

  @override
  String get caption => 'Caption';

  @override
  String get captionHint => 'Write a caption…';

  @override
  String get informCaption => 'Write a caption';

  @override
  String get titleOptional => 'Title (optional)';

  @override
  String get titleOptionalHint => 'If left empty, the first line of the caption is used';

  @override
  String postPhotoOf(String position) {
    return 'Photo $position';
  }

  @override
  String get composerRemovePhoto => 'Remove photo';

  @override
  String get composerCover => 'Cover';

  @override
  String get composerAspectSquare => 'Square';

  @override
  String get composerAspectPortrait => 'Portrait';

  @override
  String get composerAspectLandscape => 'Landscape';

  @override
  String get mediaPhoto => 'Photo';

  @override
  String get mediaCamera => 'Camera';

  @override
  String get publishInTerritory => 'Post to the territory';

  @override
  String get removeImage => 'Remove image';

  @override
  String get servicesIntroPrefix => 'Everything life in ';

  @override
  String get servicesIntroSuffix => ' needs: economy, services, decisions and care for the place.';

  @override
  String get myAccount => 'My account';

  @override
  String get settings => 'Settings';

  @override
  String get messages => 'Messages';

  @override
  String get residencyCta => 'Confirm your residency to post alerts, vote and open your store.';

  @override
  String get confirmResidency => 'Confirm residency';

  @override
  String get editInterests => 'Edit interests';

  @override
  String get exploreTools => 'Territory tools';

  @override
  String get postingInYourTerritory => 'Posting in your territory';

  @override
  String get errorPickImage => 'Could not open the camera or gallery. Check the app permissions.';

  @override
  String commentsCount(String count) {
    return '${count} comments';
  }

  @override
  String get commentsOne => '1 comment';

  @override
  String get saved => 'Saved';

  @override
  String get savedTabPosts => 'Posts';

  @override
  String get savedTabMarket => 'Market';

  @override
  String get savedEmpty => 'Nothing saved yet';

  @override
  String get savedEmptyHint => 'Tap the bookmark on a post to keep it here.';

  @override
  String get savedMarketEmpty => 'Market items you save will show up here.';

  @override
  String get marketItemSave => 'Save';

  @override
  String get marketItemUnsave => 'Remove from saved';

  @override
  String get marketItemSaved => 'Saved. Find it in Profile › Saved › Market.';

  @override
  String get marketItemUnsaved => 'Removed from saved.';

  @override
  String get marketItemSaveError => 'Couldn\'t save right now.';

  @override
  String get marketItemUnavailable => 'Unavailable now';

  @override
  String get productOtherTerritory => 'This product is from another territory. To buy it, switch to its territory in Explore.';

  @override
  String get savedRemove => 'Remove from saved';

  @override
  String get settingsAccount => 'Account';

  @override
  String get settingsPreferences => 'Preferences';

  @override
  String get themeDark => 'Dark';

  @override
  String get themeLight => 'Light';

  @override
  String get themeSystem => 'System';

  @override
  String get chatEmpty => 'Say hello to start the conversation.';

  @override
  String mapPointsCount(String count) {
    return '${count} places';
  }

  @override
  String get mapPointsOne => '1 place';

  @override
  String get mapLegendPlaces => 'Places';

  @override
  String get mapLegendWater => 'Water';

  @override
  String get mapLegendEvents => 'Events';

  @override
  String get mapLegendAlerts => 'Alerts';

  @override
  String get mapLegendPosts => 'Posts';

  @override
  String get mapLocate => 'My location';

  @override
  String get mapPointsUnavailable => 'Places unavailable';

  @override
  String votingEndsOn(String date) {
    return 'ends on ${date}';
  }

  @override
  String get votingEnded => 'closed';

  @override
  String get chooseOption => 'Choose an option';

  @override
  String get confirmVote => 'Confirm vote';

  @override
  String get residentsOnlyVoteNotice => 'Only residents vote in resident votes. Confirm residency to take part.';

  @override
  String votesCountLabel(String count) {
    return '${count} votes';
  }

  @override
  String get oneVoteLabel => '1 vote';

  @override
  String get votingWinner => 'winner';

  @override
  String get openStoreTitle => 'Open your store';

  @override
  String get openStoreLead => 'Sell products and services straight to your community, with PIX payments.';

  @override
  String get storeBenefitListTitle => 'List products and services';

  @override
  String get storeBenefitListBody => 'Food, crafts, tours, classes.';

  @override
  String get storeBenefitPixTitle => 'Get paid via PIX';

  @override
  String get storeBenefitPixBody => 'Payment happens right in the app.';

  @override
  String get storeBenefitLocalTitle => 'Local trust';

  @override
  String get storeBenefitLocalBody => 'Buyers and sellers from the same territory.';

  @override
  String get storeBenefitNoFeeTitle => 'No monthly fee';

  @override
  String get storeBenefitNoFeeBody => 'You only pay a fee when you sell through the app.';

  @override
  String get storeFeeTitle => 'Market fee';

  @override
  String get storeFeeDetailNoRate => 'No monthly fee: a fee only on sales confirmed in the app, taken from your payout.';

  @override
  String storeFeeSplit(String fund, String implementer, String platform) {
    return 'Of the fee, ${fund}% goes to the territory fund, ${implementer}% to whoever runs Arah here and ${platform}% to the platform.';
  }
  @override
  String get storeFeeOffApp => 'Sales arranged in chat and paid outside the app have no fee.';

  @override
  String get feeItemProducts => 'Products';

  @override
  String get feeItemServices => 'Services';

  @override
  String feePerUnit(String amount) {
    return '${amount} per unit';
  }
  @override
  String storeFeeDetailList(String list) {
    return 'No monthly fee. A fee only on sales confirmed in the app, taken from your payout: ${list}.';
  }
  @override
  String get territoryFeesTitle => 'Fee and split';

  @override
  String get territoryFeesLead => 'How much Arah keeps from each sale confirmed in the app in this territory and where it goes. A new fee applies to orders placed after saving; a new split applies to payments from now on (orders already paid keep the split of their time).';

  @override
  String get territoryFeesRatesTitle => 'Fee per sale';

  @override
  String get territoryFeesProductPercent => 'Products (%)';

  @override
  String get territoryFeesServicePercent => 'Services (%)';

  @override
  String get territoryFeesSplitTitle => 'Fee split';

  @override
  String get territoryFeesImplementer => 'Local implementer (%)';

  @override
  String get territoryFeesFund => 'Territory fund (%)';

  @override
  String get territoryFeesPlatform => 'Platform (%)';

  @override
  String territoryFeesSum(String total) {
    return 'Total: ${total}% (must be 100%)';
  }
  @override
  String territoryFeesFloor(String min) {
    return 'The platform share can\'t go below ${min}%.';
  }
  @override
  String get territoryFeesSave => 'Save';

  @override
  String get territoryFeesSaved => 'Saved. The fee applies to new orders and the split to payments from now on.';

  @override
  String get territoryFeesSaveError => 'Couldn\'t save.';

  @override
  String get territoryFeesLoadError => 'Couldn\'t load the fee.';

  @override
  String get territoryFeesReadOnly => 'Only the elected curators change the fee and split.';




  @override
  String saleFeeLine(String status, String fee) {
    return '${status} · fee ${fee}';
  }

  @override
  String storeFeeDetail(String percent) {
    return 'No monthly fee: ${percent}% of each sale confirmed in the app, taken from your payout.';
  }

  @override
  String get openMyStore => 'Open my store';

  @override
  String get osStartTitle => 'Where do you start?';

  @override
  String get osStartEligibility => 'To open a store you need to be a confirmed resident of the territory.';

  @override
  String get osFromScratch => 'Start from scratch';

  @override
  String get osFromScratchBody => 'You fill in the name and contacts.';

  @override
  String get osFromMap => 'My business is already on the map';

  @override
  String get osFromMapBody => 'Pick the place: name and contacts come filled in and the curators confirm it\'s yours.';

  @override
  String get osSearchPlaces => 'Search a place by name';

  @override
  String get osNoPlaces => 'No place with that name on the map.';

  @override
  String get osPlacesError => 'Couldn\'t load the places on the map.';

  @override
  String get osDetailsTitle => 'Your store';

  @override
  String get osWhatsapp => 'WhatsApp';

  @override
  String get osPhone => 'Phone';

  @override
  String get osInstagram => 'Instagram';

  @override
  String get osReceiveTitle => 'How do you want to get paid?';

  @override
  String get osReceiveChat => 'Arrange in chat';

  @override
  String get osReceiveChatBody => 'Buyers talk to you and pay outside the app. No fee, nothing to fill in.';

  @override
  String get osReceiveApp => 'Get paid in the app';

  @override
  String get osReceiveAppBody => 'Pix in the app, with receipt and payout. Needs tax details and a payout account; no monthly fee.';

  @override
  String get osReviewTitle => 'All set?';

  @override
  String osReviewPlace(String name) {
    return 'Place on the map: ${name} (curators confirm)';
  }
  @override
  String get osDoneTitle => 'Your store is live!';

  @override
  String get osDoneBody => 'It already shows in the territory Market.';

  @override
  String osDoneClaim(String name) {
    return 'We asked the curators to confirm ${name} is yours.';
  }
  @override
  String get osDoneClaimFailed => 'Couldn\'t request the place now. You can try again in My store.';

  @override
  String get osFirstProduct => 'Add first product';

  @override
  String get osSetupReceiving => 'Set up payouts';

  @override
  String get osLater => 'Not now';

  @override
  String get placeClaimRowTitle => 'Place on the map';

  @override
  String placeClaimPendingDetail(String name) {
    return '${name}: waiting for curators';
  }
  @override
  String placeClaimApprovedDetail(String name) {
    return '${name}: confirmed';
  }
  @override
  String placeClaimRejectedDetail(String name) {
    return '${name}: not confirmed';
  }
  @override
  String get placeClaimNoneDetail => 'Link your store to a place on the map';

  @override
  String get placeClaimsTitle => 'Stores on the map';

  @override
  String get placeClaimsEmpty => 'No requests waiting.';

  @override
  String get placeClaimsLoadError => 'Couldn\'t load the requests.';

  @override
  String get placeClaimApprove => 'Confirm';

  @override
  String get placeClaimReject => 'Decline';

  @override
  String placeClaimLine(String store, String person) {
    return '${store} · requested by ${person}';
  }
  @override
  String get placeClaimDecided => 'Request decided.';

  @override
  String get placeClaimDecideError => 'Couldn\'t decide right now.';

  @override
  String get placeClaimTaken => 'This place already has a confirmed store.';

  @override
  String get placeClaimNeedsStore => 'Open your store before requesting the place.';

  @override
  String placeStoreOnArah(String name) {
    return 'Store on Arah: ${name}';
  }
  @override
  String get placeStoreSeeMarket => 'See in the Market';

  @override
  String get placeIsYours => 'Is this your business? Open your store here';

  @override
  String get marketDemoCreate => 'Create demo data';

  @override
  String marketDemoCreated(String stores) {
    return 'Demo data created: ${stores} fictional stores, an event and a vote.';
  }
  @override
  String get marketDemoAlready => 'The demo data was already here.';

  @override
  String get marketDemoError => 'Couldn\'t create the demo data.';

  @override
  String storeActiveIn(String territory) {
    return 'Store open in ${territory}';
  }

  @override
  String get storeDetailsTitle => 'Store details';

  @override
  String curatorOf(String territory) {
    return 'You curate ${territory}';
  }

  @override
  String get curatorLead => 'Look after the feed, the map and the community.';

  @override
  String get provisionalCuratorNote => 'Provisional curator: until the curator election, decisions about residents, moderation, credits, fees and the finance team stay with the Arah team. You can already turn on features, validate places and alerts and invite neighbours.';

  @override
  String get curationQueueTitle => 'Curation queue';

  @override
  String get curationStatResidents => 'Residents';

  @override
  String get curationStatPending => 'In curation';

  @override
  String get curationStatDecided => 'Decided';

  @override
  String get curationQueueEmpty => 'Curation queue cleared. Nice work!';

  @override
  String get curationVotingsTitle => 'Territory votes';

  @override
  String get curationOpenVoting => 'Start a new vote';

  @override
  String get curationOpenVotingHint => 'Council, representatives, consultations';

  @override
  String get moderationStatusDone => 'Done';

  @override
  String get moderationStatusCancelled => 'Cancelled';

  @override
  String get moderationStatusAuto => 'Automatic';

  @override
  String get addToCartAction => 'Add to bag';

  @override
  String get marketNotice => 'Local economy: buy from people who live here.';

  @override
  String get marketDisabledTitle => 'The Market isn\'t active here yet';

  @override
  String marketDisabledTitleIn(String name) {
    return 'The Market isn\'t active in $name yet';
  }
  @override
  String get marketDisabledBody => 'Territory curators turn the Market on in the territory\'s features. Once it\'s on, local stores show up here.';

  @override
  String get marketDisabledAction => 'See territory features';

  @override
  String get subscriptionsLead => 'Recurring support that keeps the community infrastructure alive and independent.';

  @override
  String get supportTerritory => 'Support the territory';

  @override
  String get currentPlan => 'Current plan';

  @override
  String get choosePlan => 'Choose a plan';

  @override
  String get noPlans => 'No plans available right now.';

  @override
  String get settingsPrivacySafety => 'Privacy and safety';

  @override
  String get settingsAbout => 'About and terms';

  @override
  String get termsOfUse => 'Terms of use';

  @override
  String get privacyPolicy => 'Privacy policy';

  @override
  String policyVersionLabel(String version, String date) {
    return 'Version ${version} · effective ${date}';
  }

  @override
  String get policyUnavailable => 'No document in effect has been published yet.';

  @override
  String get policyLoadError => 'Could not load the document.';

  @override
  String get policyGateTitle => 'Before you continue';

  @override
  String get policyGateIntro => 'We updated the documents below. To keep using Arah, please read and accept them.';

  @override
  String get policyGateRead => 'Read';

  @override
  String get policyGateAccept => 'I have read and accept';

  @override
  String get policyGateAcceptError => 'Could not record your acceptance. Please try again.';

  @override
  String get exportMyData => 'Export my data';

  @override
  String get exportMyDataHint => 'A copy of everything Arah keeps about you (LGPD).';

  @override
  String get exportReadyTitle => 'Your data is ready';

  @override
  String exportReadyBody(String size, String sections) {
    return '${size} of JSON, including: ${sections}.';
  }

  @override
  String get exportCopy => 'Copy JSON';

  @override
  String get exportCopied => 'Data copied to the clipboard.';

  @override
  String get exportError => 'Could not export your data right now.';

  @override
  String get deleteAccount => 'Delete account';

  @override
  String get deleteAccountTitle => 'Delete your account?';

  @override
  String get deleteAccountBody => 'Your personal data will be anonymized and you will leave every territory. This cannot be undone.';

  @override
  String get deleteAccountConfirmHint => 'Type DELETE to confirm';

  @override
  String get deleteAccountConfirmWord => 'DELETE';

  @override
  String get deleteAccountDone => 'Account deleted. Goodbye.';

  @override
  String get deleteAccountError => 'Could not delete the account right now.';

  @override
  String get blockedAccounts => 'Blocked accounts';

  @override
  String get blockedAccountsEmpty => 'You have not blocked anyone.';

  @override
  String get unblock => 'Unblock';

  @override
  String unblockedUser(String name) {
    return '${name} was unblocked.';
  }

  @override
  String get reportPost => 'Report post';

  @override
  String reportUser(String name) {
    return 'Report ${name}';
  }

  @override
  String blockUser(String name) {
    return 'Block ${name}';
  }

  @override
  String blockUserTitle(String name) {
    return 'Block ${name}?';
  }

  @override
  String get blockUserBody => 'You will stop seeing this person\'s posts and messages, and they won\'t be notified. You can unblock them in Settings.';

  @override
  String get block => 'Block';

  @override
  String blockedUser(String name) {
    return '${name} was blocked.';
  }

  @override
  String get blockError => 'Could not block right now.';

  @override
  String get reportTitle => 'Why are you reporting this?';

  @override
  String get reportSubtitle => 'Reports are anonymous and go to the territory\'s curators.';

  @override
  String get reportReasonSpam => 'Spam or scam';

  @override
  String get reportReasonHarassment => 'Harassment or bullying';

  @override
  String get reportReasonHate => 'Hate speech';

  @override
  String get reportReasonMisinformation => 'False information';

  @override
  String get reportReasonInappropriate => 'Inappropriate content';

  @override
  String get reportReasonOther => 'Something else';

  @override
  String get reportDetailsHint => 'Tell us more (optional)';

  @override
  String get reportSubmit => 'Submit report';

  @override
  String get reportSent => 'Report sent. Thanks for looking after the territory.';

  @override
  String get reportAlreadySent => 'You had already reported this; we are on it.';

  @override
  String get reportError => 'Could not send the report.';

  @override
  String get someone => 'this person';

  @override
  String get moreActions => 'More actions';

  @override
  String get unblockError => 'Could not unblock right now.';

  @override
  String get exportCopyError => 'Could not copy. Please try again.';

  @override
  String get markAllRead => 'Mark all as read';

  @override
  String get markAllReadError => 'Could not mark them as read right now.';

  @override
  String get appLanguage => 'Language';

  @override
  String get changePhoto => 'Change photo';

  @override
  String get photoPickError => 'Could not open the photo.';

  @override
  String get profileUpdateError => 'Could not save your profile right now.';

  @override
  String get connectionPrivacy => 'Connection privacy';

  @override
  String get privacyWhoCanAddMe => 'Who can add me';

  @override
  String get privacyAddAnyone => 'Anyone';

  @override
  String get privacyAddResidents => 'Residents only';

  @override
  String get privacyAddConnections => 'Only friends of friends';

  @override
  String get privacyAddNobody => 'No one';

  @override
  String get privacyWhoCanSee => 'Who can see my connections';

  @override
  String get privacySeeOnlyMe => 'Only me';

  @override
  String get privacySeeConnections => 'My connections';

  @override
  String get privacySeeTerritory => 'People in the territory';

  @override
  String get privacySeeEveryone => 'Everyone';

  @override
  String get privacyShowInProfile => 'Show connections on my profile';

  @override
  String get privacySaveError => 'Could not save your privacy settings right now.';

  @override
  String get eventCancel => 'Cancel event';

  @override
  String get eventCancelTitle => 'Cancel this event?';

  @override
  String get eventCancelBody => 'People who are interested or going will see it as cancelled. This cannot be undone.';

  @override
  String get eventCancelled => 'Event cancelled.';

  @override
  String get eventIsCancelled => 'This event was cancelled.';

  @override
  String eventOrganizedBy(String name) {
    return 'Organized by ${name}';
  }

  @override
  String get eventWhoIsGoing => 'Who is going';

  @override
  String eventCounts(String confirmed, String interested) {
    return '${confirmed} going · ${interested} interested';
  }

  @override
  String get eventWithdraw => 'Withdraw';

  @override
  String get eventParticipantsError => 'Could not load who is going.';

  @override
  String get eventNoParticipants => 'No one has joined yet.';

  @override
  String get eventGoingLabel => 'going';

  @override
  String get eventInterestedLabel => 'interested';

  @override
  String get eventCancelledChip => 'Cancelled';

  @override
  String get membershipVisitorHint => 'Visitors see what is public. Residents take part in everything in the territory.';

  @override
  String get residencyNotVerified => 'Residency not verified yet.';

  @override
  String get residencyVerifiedLocation => 'Residency verified by location.';

  @override
  String residencyVerifiedLocationOn(String date) {
    return 'Residency verified by location on ${date}.';
  }

  @override
  String get residencyVerifiedDocument => 'Residency verified by document.';

  @override
  String residencyVerifiedDocumentOn(String date) {
    return 'Residency verified by document on ${date}.';
  }

  @override
  String get residencyVerifyTitle => 'Verify residency';

  @override
  String get residencyVerifyLocationHint => 'Instant, if you are in the territory right now.';

  @override
  String get residencySendDocument => 'Send proof of address';

  @override
  String get residencySendDocumentHint => 'Utility bill or lease. Kept private: only curators see it.';

  @override
  String get residencyDocumentSent => 'Proof sent to the curators.';

  @override
  String get residencyDocumentSentTitle => 'Proof under review';

  @override
  String get residencyDocumentSentHint => 'The territory curators will review it and let you know.';

  @override
  String get productDetailTitle => 'Product';

  @override
  String get askSeller => 'Ask the seller';

  @override
  String get askSellerHint => 'What would you like to know? (delivery, size, pickup…)';

  @override
  String get askSellerSent => 'Question sent. The store will reply here or through its contact.';

  @override
  String get askSellerError => 'Could not send the question.';

  @override
  String get sellerContact => 'Store contact';

  @override
  String get ratingsTitle => 'Reviews';

  @override
  String get rateProduct => 'Rate';

  @override
  String ratingSummary(String average, String count) {
    return '${average} · ${count} reviews';
  }

  @override
  String get ratingsLoadError => 'Could not load the reviews.';

  @override
  String get noRatingsYet => 'No reviews yet.';

  @override
  String starsLabel(String count) {
    return '${count} stars';
  }

  @override
  String get ratingCommentHint => 'Tell us how it went (optional)';

  @override
  String get ratingSubmit => 'Submit review';

  @override
  String get ratingSent => 'Review sent. Thank you!';

  @override
  String get ratingError => 'Could not send the review.';

  @override
  String get starsLabelOne => '1 star';

  @override
  String ratingSummaryOne(String average) {
    return '${average} · 1 review';
  }

  @override
  String get numbersThisMonth => 'This month';

  @override
  String get numbersSales => 'Paid sales';

  @override
  String get numbersSold => 'Products total';

  @override
  String get numbersStays => 'Stays starting';

  @override
  String get numbersNights => 'Nights booked';

  @override
  String get numbersAgreed => 'Agreed amount';

  @override
  String get numbersWaitingReply => 'Requests waiting for your reply';

  @override
  String numbersLastMonth(String value) {
    return 'Last month: ${value}';
  }

  @override
  String get numbersError => 'Could not load your numbers.';

  @override
  String get storeSalesTitle => 'Sales';

  @override
  String get storeSalesEmpty => 'No sales yet. When someone pays, it shows up here.';

  @override
  String get storeSalesError => 'Could not load sales.';

  @override
  String get saleStatusPending => 'Waiting for release';

  @override
  String get saleStatusReady => 'Ready for payout';

  @override
  String get saleStatusProcessing => 'Payout in progress';

  @override
  String get saleStatusPaid => 'Paid out';

  @override
  String get saleStatusFailed => 'Failed';

  @override
  String get saleStatusCanceled => 'Canceled';

  @override
  String get receivedInquiriesTitle => 'Questions received';

  @override
  String get receivedInquiriesEmpty => 'No questions yet.';

  @override
  String get receivedInquiriesError => 'Could not load the questions.';

  @override
  String get inquiryNoMessage => 'Wants to know more about this product.';

  @override
  String get directTab => 'Messages';

  @override
  String get noDirectMessages => 'No conversations yet.';

  @override
  String get noDirectMessagesHint => 'Tap ⋯ on a post or comment to message someone in the territory.';

  @override
  String get directNewConversation => 'New conversation';

  @override
  String directYouPrefix(String text) {
    return 'You: ${text}';
  }

  @override
  String directUnreadLabel(String name) {
    return '${name}, unread message';
  }

  @override
  String sendMessageTo(String name) {
    return 'Message ${name}';
  }

  @override
  String get directDisabled => 'Direct messages are turned off in this territory.';

  @override
  String get directOpenError => 'Could not open the conversation.';

  @override
  String get mapSuggestPlace => 'Suggest a place';

  @override
  String get featuresTitle => 'Territory features';

  @override
  String get featuresLead => 'A new territory starts with everything off. Turn on what the community will use; you can change it anytime.';

  @override
  String get featuresManageHint => 'Market, chat, connections and more';

  @override
  String get featuresLoadError => 'Could not load the features.';

  @override
  String get featuresSaveError => 'Could not save. Try again.';

  @override
  String get featureMarketplace => 'Market';

  @override
  String get featureMarketplaceDetail => 'Residents open stores and sell products and services.';

  @override
  String get featureChat => 'Chat';

  @override
  String get featureChatDetail => 'Turns on conversations in the territory.';

  @override
  String get featureChatPublicChannel => 'Public channel';

  @override
  String get featureChatPublicChannelDetail => 'Open conversation for anyone visiting the territory.';

  @override
  String get featureChatResidentsChannel => 'Residents channel';

  @override
  String get featureChatResidentsChannelDetail => 'Residents-only conversation.';

  @override
  String get featureChatGroups => 'Groups';

  @override
  String get featureChatGroupsDetail => 'Verified residents create groups.';

  @override
  String get featureChatDm => 'Direct messages';

  @override
  String get featureChatDmDetail => 'One-to-one conversations.';

  @override
  String get featureConnections => 'Connections';

  @override
  String get featureConnectionsDetail => 'People connect with each other.';

  @override
  String get featureAlertPosts => 'Alerts in the feed';

  @override
  String get featureAlertPostsDetail => 'Alert posts show up in the feed.';

  @override
  String get featureEventPosts => 'Events in the feed';

  @override
  String get featureEventPostsDetail => 'Events show up in the feed.';

  @override
  String get featureImages => 'Photos in posts';

  @override
  String get featureImagesDetail => 'Residents attach photos.';

  @override
  String get featurePostEditingDisabled => 'Lock post editing';

  @override
  String get featurePostEditingDisabledDetail => 'Authors can only delete and post again.';

  @override
  String get validationsTitle => 'Places and alerts to review';

  @override
  String get validationsLead =>
      'Residents suggest places and report alerts. Approving a place makes it official and visible to everyone; approving an alert posts it to the feed when the territory shows alerts in the feed.';

  @override
  String get validationsManageHint => 'Places suggested on the map and alerts';

  @override
  String get validationsEmpty => 'Nothing waiting for review.';

  @override
  String get validationsRefresh => 'Refresh';

  @override
  String get validationsLoadError => 'Could not load what is waiting for review.';

  @override
  String get validationsPlaces => 'Suggested places';

  @override
  String get validationsAlerts => 'Alerts';

  @override
  String get validationApprove => 'Approve';

  @override
  String get validationReject => 'Reject';

  @override
  String get validationApproved => 'Approved.';

  @override
  String get validationRejected => 'Rejected.';

  @override
  String get validationError => 'Could not save the decision. Try again.';

  @override
  String get entryTitle => 'Your territory';

  @override
  String get entryLocating => 'Finding where you are…';

  @override
  String entryEntering(String name) {
    return 'Entering $name…';
  }

  @override
  String entryFirstTitle(String name) {
    return 'You are the first person on Arah in $name';
  }

  @override
  String get entryFirstBody => 'Nobody has signed up as a resident here yet. When you enter, this place starts to exist on Arah. If you live here, you can found the territory and invite your neighbours.';

  @override
  String entryEnterButton(String name) {
    return 'Enter $name';
  }

  @override
  String get entryNotHere => 'Not here? Search another place';

  @override
  String get entrySearchTitle => 'Where are you?';

  @override
  String get entrySearchLeadNoLocation => 'We couldn\'t get your location. Search for your neighbourhood or city by name.';

  @override
  String get entrySearchLead => 'Search for your neighbourhood or city by name.';

  @override
  String get entrySearchHint => 'Neighbourhood or city';

  @override
  String get entrySearchEmpty => 'Nothing found with that name.';

  @override
  String get entryUseLocation => 'Use my location';

  @override
  String get entryNewPlace => 'Not on Arah yet: you\'ll be the first';

  @override
  String entryNeighborhoodOf(String name) {
    return 'Neighbourhood of $name';
  }

  @override
  String get entryCity => 'City';

  @override
  String get entryError => 'Couldn\'t enter right now. Try again.';

  @override
  String get entryNearby => 'Near you';

  @override
  String validationConfirmations(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$count confirmations',
      one: '1 confirmation',
      zero: 'no confirmations',
    );
    return '$_temp0';
  }

  @override
  String get mapPickHint => 'Tap the map where the place is.';

  @override
  String get mapPickOutside => 'Tap inside the territory outline.';

  @override
  String get mapSuggestHint => 'Residents confirm it before it becomes an official place in the territory.';

  @override
  String get mapPlaceName => 'Place name';

  @override
  String get mapSendSuggestion => 'Send suggestion';

  @override
  String get mapPlaceSuggested => 'Suggestion sent. It is up to residents now.';

  @override
  String get mapSuggestError => 'Could not send the suggestion.';

  @override
  String get mapConfirmPlace => 'Confirm it exists';

  @override
  String get mapPlaceConfirmed => 'Thanks for confirming.';

  @override
  String get mapConfirmResidentsOnly => 'Only residents can confirm places.';

  @override
  String get mapConfirmError => 'Could not confirm.';

  @override
  String get placeCategoryBusiness => 'Shop or service';

  @override
  String get placeCategoryGovernment => 'Public office';

  @override
  String get placeCategoryPublic => 'Public space';

  @override
  String get placeCategoryNature => 'Natural area';

  @override
  String get personProfileTitle => 'Profile';

  @override
  String viewProfileOf(String name) {
    return 'View ${name}\'s profile';
  }

  @override
  String personMemberSince(String date) {
    return 'On Arah since ${date}';
  }

  @override
  String get personSendMessage => 'Message';

  @override
  String get personConnect => 'Connect';

  @override
  String get personConnected => 'Connected';

  @override
  String get personRequestSent => 'Request sent';

  @override
  String get personRequestReceived => 'Answer request';

  @override
  String personConnectSent(String name) {
    return 'Connection request sent to ${name}.';
  }

  @override
  String get personConnectError => 'Could not send the connection request.';

  @override
  String get personStatEvents => 'Events';

  @override
  String get personStatPlaces => 'Places';

  @override
  String get personProfilePrivate => 'Private profile';

  @override
  String personProfilePrivateHint(String name) {
    return '${name} shows their profile only to some people.';
  }

  @override
  String get personProfileNotFound => 'Person not found.';

  @override
  String personBlockedNotice(String name) {
    return 'You blocked ${name}. Unblock them in Settings to talk again.';
  }

  @override
  String get residencyRequestsTitle => 'Residency requests';

  @override
  String get residencyRequestsLead => 'People who asked to become residents and reached you. Approving makes them residents of the territory.';

  @override
  String get residencyRequestsEmpty => 'No requests waiting.';

  @override
  String get residencyRequestsLoadFailed => 'Couldn\'t check the requests right now.';

  @override
  String get residencyRequestsEmptyHint => 'When someone asks to become a resident and the request reaches you, it shows up here.';

  @override
  String residencyRequestAsked(String time) {
    return 'request · ${time}';
  }

  @override
  String get residencyRequestApprove => 'Approve';

  @override
  String get residencyRequestReject => 'Decline';

  @override
  String residencyRequestRejectTitle(String name) {
    return 'Decline ${name}\'s request?';
  }

  @override
  String get residencyRequestRejectBody => 'They stay a visitor and can ask again later.';

  @override
  String residencyRequestApproved(String name) {
    return '${name} is now a resident.';
  }

  @override
  String residencyRequestRejected(String name) {
    return '${name}\'s request declined.';
  }

  @override
  String get residencyRequestForbidden => 'This request is no longer yours to answer.';

  @override
  String get residencyRequestError => 'Could not answer the request.';

  @override
  String residencyRequestsWaiting(String count) {
    return '${count} waiting for an answer';
  }

  @override
  String residencyRequestTerritory(String name) {
    return 'to live in ${name}';
  }

  @override
  String get residencyRequestAlreadyDecided => 'Someone else already answered this request.';

  @override
  String get couponHave => 'I have a coupon';

  @override
  String get couponCode => 'Coupon code';

  @override
  String get couponApply => 'Apply';

  @override
  String get couponRemove => 'Remove';

  @override
  String couponApplied(String name, String discount) {
    return 'Coupon ${name}: ${discount}';
  }

  @override
  String couponPercentOff(String value) {
    return '${value}% off';
  }

  @override
  String couponAmountOff(String amount) {
    return '${amount} off';
  }

  @override
  String couponYouPay(String price) {
    return 'You pay ${price}';
  }

  @override
  String get couponNotFound => 'Coupon not found.';

  @override
  String get couponInvalid => 'This coupon expired or is no longer valid.';

  @override
  String get couponCheckError => 'Could not check the coupon.';

  @override
  String get metricsLead => 'Last 30 days in the territory. Members is the total of residents; new are those who joined in the period.';

  @override
  String metricsLeadNamed(String name) {
    return 'Last 30 days in ${name}. Members is the total of residents; new are those who joined in the period.';
  }

  @override
  String get metricsMembers => 'Members';

  @override
  String get metricsNewMembers => 'New members';

  @override
  String get metricsPosts => 'Posts';

  @override
  String get metricsEvents => 'Events';

  @override
  String get metricsMarket => 'Market';

  @override
  String metricsSales(String count, String amount) {
    return '${count} sales · ${amount}';
  }

  @override
  String get residencyRequestViewProof => 'View proof';

  @override
  String get residencyRequestProofForbidden => 'Only the territory curators can see the proof.';

  @override
  String get residencyRequestProofError => 'Could not open the proof.';

  @override
  String get residencyRequestProofUnreadable => 'This file cannot be shown here.';

  @override
  String get inquiryAnswered => 'Answered';

  @override
  String get inquiryReplyTitle => 'Reply to question';

  @override
  String get inquiryReplyHint => 'Your reply (the person sees it on the product)';

  @override
  String get inquiryReplySend => 'Send reply';

  @override
  String get inquiryReplyUpdate => 'Update reply';

  @override
  String get inquiryReplySent => 'Reply sent.';

  @override
  String get inquiryReplyError => 'Could not send the reply.';

  @override
  String get myQuestionsTitle => 'Your questions';

  @override
  String storeReplied(String reply) {
    return 'The store replied: ${reply}';
  }

  @override
  String get waitingStoreReply => 'Waiting for the store to reply.';

  @override
  String get votingTypeElection => 'Election';

  @override
  String get electionCandidatesLabel => 'Candidates';

  @override
  String get electionCandidatesHint => 'Only residents of the territory can run. The name appears on the ballot.';

  @override
  String get addCandidate => 'Add candidate';

  @override
  String get removeCandidate => 'Remove candidate';

  @override
  String get candidatePitchLabel => 'Proposal (optional)';

  @override
  String get electionNeedsTwoCandidates => 'An election needs at least 2 candidates.';

  @override
  String get searchResidentsHint => 'Search residents by name';

  @override
  String get noResidentsFound => 'No residents found.';

  @override
  String get demandsLead => 'Ask the territory for what you need or offer what you can do. Neighbors reply.';

  @override
  String get demandsTabOpen => 'Open';

  @override
  String get demandsTabMine => 'My requests';

  @override
  String get demandsEmptyOpen => 'No open requests here.';

  @override
  String get demandsEmptyOpenHint => 'Need something? Ask the territory.';

  @override
  String get demandsEmptyMine => 'You have not asked for anything yet.';

  @override
  String get demandAsk => 'Ask or offer';

  @override
  String get demandNewTitle => 'New request';

  @override
  String get demandKindItem => 'Item';

  @override
  String get demandKindService => 'Service';

  @override
  String get demandTitleLabel => 'What are you looking for?';

  @override
  String get demandDescriptionLabel => 'Details (optional)';

  @override
  String get demandCategoryLabel => 'Category (optional)';

  @override
  String get demandBudgetLabel => 'How much you can pay (optional)';

  @override
  String get demandResidentsOnly => 'Residents only';

  @override
  String get demandPublish => 'Publish request';

  @override
  String get demandCreated => 'Request published.';

  @override
  String get demandOnlyResidents => 'Only residents can ask. Confirm your residency to ask.';

  @override
  String get demandNoOffers => 'No offers yet';

  @override
  String get demandOneOffer => '1 offer';

  @override
  String demandOffersCount(String count) {
    return '${count} offers';
  }

  @override
  String demandBy(String name) {
    return 'Requested by ${name}';
  }

  @override
  String demandBudget(String amount) {
    return 'Up to ${amount}';
  }

  @override
  String demandNeededBy(String date) {
    return 'Needed by ${date}';
  }

  @override
  String get demandStatusActive => 'Open';

  @override
  String get demandStatusAccepted => 'Agreed';

  @override
  String get demandStatusFulfilled => 'Fulfilled';

  @override
  String get demandStatusCancelled => 'Cancelled';

  @override
  String get offerStatusPending => 'Waiting';

  @override
  String get offerStatusAccepted => 'Chosen';

  @override
  String get offerStatusDeclined => 'Not chosen';

  @override
  String get offerStatusWithdrawn => 'Withdrawn';

  @override
  String get demandOffersTitle => 'Offers';

  @override
  String get demandYourOffer => 'Your offer';

  @override
  String get demandMakeOffer => 'Make an offer';

  @override
  String get demandOfferMessageLabel => 'What you offer';

  @override
  String get demandOfferPriceLabel => 'Price (blank: free or to agree)';

  @override
  String get demandOfferAvailabilityLabel => 'When you can (optional)';

  @override
  String get demandOfferSend => 'Send offer';

  @override
  String get demandOfferSent => 'Offer sent.';

  @override
  String get demandOfferFree => 'Free or to agree';

  @override
  String get demandAccept => 'Choose';

  @override
  String get demandDecline => 'Decline';

  @override
  String get demandWithdraw => 'Withdraw';

  @override
  String get demandCancel => 'Cancel request';

  @override
  String get demandFulfill => 'Mark as fulfilled';

  @override
  String get demandCancelConfirm => 'Cancel this request? Open offers will be declined.';

  @override
  String get demandTalk => 'Message';

  @override
  String get demandClosedForOffers => 'This request is no longer taking offers.';

  @override
  String get demandOfferHint => 'Only the requester sees your offer.';

  @override
  String get demandActionError => 'Could not complete. Try again.';

  @override
  String get demandAcceptedMsg => 'Offer chosen. Agree on the details by message.';

  @override
  String get demandFulfilledMsg => 'Request marked as fulfilled.';

  @override
  String get demandCancelledMsg => 'Request cancelled.';

  @override
  String get demandNoOffersForYou => 'No offers yet. We will let you know when one arrives.';

  @override
  String get demandDeclinedMsg => 'Offer declined.';

  @override
  String get demandWithdrawnMsg => 'You withdrew your offer.';

  @override
  String get demandCounter => 'Counter-offer';

  @override
  String get demandCounterTitle => 'Make a counter-offer';

  @override
  String demandCounterHint(String name) {
    return 'Tell $name what price or time would work better. Whatever you leave blank stays the same.';
  }

  @override
  String demandCounterWhenHint(String name) {
    return 'Tell $name when would work better.';
  }

  @override
  String get demandCounterPriceLabel => 'New price';

  @override
  String get demandCounterWhenLabel => 'When would work better';

  @override
  String get demandCounterSend => 'Send counter-offer';

  @override
  String get demandCounterNothing => 'Say what changes.';

  @override
  String demandCounterWaiting(String terms) {
    return 'Your counter-offer: $terms. Waiting for a reply.';
  }

  @override
  String demandCounterReceived(String name, String terms) {
    return 'Counter-offer from $name: $terms';
  }

  @override
  String get demandCounterAccept => 'Accept counter-offer';

  @override
  String get demandCounterDecline => 'Keep as is';

  @override
  String get demandCounterSentMsg => 'Counter-offer sent.';

  @override
  String get demandCounterAcceptedMsg =>
      'It is a deal. Settle the details by message.';

  @override
  String get demandCounterDeclinedMsg =>
      'Counter-offer declined. What you offered still stands.';

  @override
  String get offerStatusWithdrawnOther => 'Withdrawn';

  @override
  String get demandInvalidAmount => 'Invalid amount. Use numbers only, like 50 or 50.90.';

  @override
  String get demandLoadMoreFailed => 'Could not load more.';

  @override
  String get demandRefreshFailed => 'Could not refresh. Showing what was already here.';

  @override
  String get producersTitle => 'Local producers';

  @override
  String get producersLead => 'Stores that produce here, with what each one has for sale.';

  @override
  String get producersEmpty => 'No store has turned on “I produce here” yet';

  @override
  String get producersEmptyHint => 'If you produce, turn on “I produce here” in Market, under My store.';

  @override
  String get producersNothingForSale => 'Nothing for sale right now';

  @override
  String get storeProducesLocally => 'I produce here';

  @override
  String get storeProducesLocallyDetail => 'The store shows up in Local producers';

  @override
  String get groupBuyProductPick => 'From a local producer (optional)';

  @override
  String get groupBuyProductPickHint => 'Pick the product, so whoever joins sees who makes it.';

  @override
  String groupBuyProductFrom(String store) {
    return 'From ${store}';
  }

  @override
  String get groupBuyProductRemove => 'Remove the product';

  @override
  String get groupBuyNextItemsSaving => 'One moment: updating the vote.';

  @override
  String get groupBuysLead => 'The more people join, the lower the price. Arrange payment with the organizer.';

  @override
  String get groupBuysTabOpen => 'Open';

  @override
  String get groupBuysTabMine => 'Mine';

  @override
  String get groupBuysEmptyOpen => 'No open group buys here.';

  @override
  String get groupBuysEmptyOpenHint => 'Gather neighbors to buy better: start a group buy.';

  @override
  String get groupBuysEmptyMine => 'You have not joined or organized any yet.';

  @override
  String get groupBuyOrganize => 'Organize a group buy';

  @override
  String get groupBuyOnlyResidents => 'Only residents organize. You can join open group buys.';

  @override
  String groupBuyOrganizedBy(String name) {
    return 'Organized by ${name}';
  }

  @override
  String groupBuyUntil(String date) {
    return 'until ${date}';
  }

  @override
  String groupBuyProgress(String count, String goal, String unit) {
    return '${count}/${goal} ${unit}';
  }

  @override
  String groupBuyEach(String price) {
    return '${price} each';
  }

  @override
  String groupBuyFrom(String count) {
    return 'from ${count}';
  }

  @override
  String groupBuySaving(String amount) {
    return 'Saving ${amount} per unit at the current tier.';
  }

  @override
  String groupBuyNextTier(String count, String price) {
    return '${count} more to drop to ${price}.';
  }

  @override
  String get groupBuyJoin => 'Join the group buy';

  @override
  String groupBuyUpdate(String count) {
    return 'Change to ${count}';
  }

  @override
  String get groupBuyJoined => 'You are taking part';

  @override
  String groupBuyMine(String count) {
    return 'You joined with ${count}';
  }

  @override
  String get groupBuyLeave => 'Leave the group buy';

  @override
  String get groupBuyQuantity => 'Quantity';

  @override
  String get groupBuyClosedNotice => 'This group buy is no longer accepting participants.';

  @override
  String get groupBuyParticipants => 'Who joined';

  @override
  String get groupBuyNoParticipants => 'Nobody has joined yet.';

  @override
  String get groupBuyConfirm => 'Close the deal';

  @override
  String get groupBuyConfirmAsk => 'Close the deal now? Nobody else can join and everyone is told the price reached.';

  @override
  String get groupBuyCancel => 'Cancel group buy';

  @override
  String get groupBuyCancelAsk => 'Cancel this group buy? Everyone who joined is told.';

  @override
  String get groupBuyStatusOpen => 'Open';

  @override
  String get groupBuyStatusConfirmed => 'Closed';

  @override
  String get groupBuyStatusCancelled => 'Cancelled';

  @override
  String get groupBuyStatusEnded => 'Deadline passed';

  @override
  String get groupBuyJoinedMsg => 'Done, you are in.';

  @override
  String get groupBuyLeftMsg => 'You left the group buy.';

  @override
  String get groupBuyConfirmedMsg => 'Deal closed. Everyone was told.';

  @override
  String get groupBuyCancelledMsg => 'Group buy cancelled.';

  @override
  String get groupBuyNewTitle => 'New group buy';

  @override
  String get groupBuyTitleLabel => 'What are we buying together?';

  @override
  String get groupBuyDescriptionLabel => 'Details (supplier, delivery, payment)';

  @override
  String get groupBuyUnitLabel => 'Unit (e.g. families, kg, boxes)';

  @override
  String get groupBuyGoalLabel => 'Goal (quantity)';

  @override
  String get groupBuyDeadlineLabel => 'Deadline to join';

  @override
  String get groupBuyPickDate => 'Pick a date';

  @override
  String get groupBuyTiersLabel => 'Price tiers';

  @override
  String get groupBuyTiersHint => 'From how many units, and the price of each. The more people, the lower the price.';

  @override
  String get groupBuyTierMin => 'From';

  @override
  String get groupBuyTierPrice => 'Price each';

  @override
  String get groupBuyAddTier => 'Add tier';

  @override
  String get groupBuyPublish => 'Start the group buy';

  @override
  String get groupBuyCreated => 'Group buy started.';

  @override
  String get groupBuyInvalidForm => 'Check the fields: goal, deadline and at least one priced tier.';

  @override
  String get groupBuyPricesMustDrop => 'The price cannot go up as the quantity grows.';

  @override
  String get groupBuyActionError => 'Could not complete. Try again.';

  @override
  String groupBuyTierHeader(String count, String unit) {
    return '${count}+ ${unit}';
  }

  @override
  String get groupBuyDecrease => 'Decrease quantity';

  @override
  String get groupBuyIncrease => 'Increase quantity';

  @override
  String get groupBuyInvalidDeadline => 'Choose a deadline between tomorrow and 180 days from now.';

  @override
  String get groupBuyRepeatLabel => 'Does this buy repeat?';

  @override
  String get groupBuyRepeatNone => 'Does not repeat';

  @override
  String get groupBuyRepeatWeekly => 'Every week';

  @override
  String get groupBuyRepeatBiweekly => 'Every 2 weeks';

  @override
  String get groupBuyRepeatFourWeeks => 'Every 4 weeks';

  @override
  String get groupBuyRepeatHint => 'When this round closes, the next one opens with the same terms. Everyone decides again whether to join.';

  @override
  String get groupBuyRepeatChangedMsg => 'Repetition updated.';

  @override
  String get groupBuyNextRound => 'See the next round';

  @override
  String groupBuyPickup(String pickup) {
    return 'Pickup: $pickup';
  }

  @override
  String get groupBuyPickupLabel => 'Where and when to pick up (optional)';

  @override
  String get groupBuyPickupHint => 'Only people who join the buy see this.';

  @override
  String get groupBuyPickupAdd => 'Say where and when to pick up';

  @override
  String get groupBuyPickupChange => 'Change where and when to pick up';

  @override
  String get groupBuyPickupSave => 'Save the pickup';

  @override
  String get groupBuyPickupSavedMsg => 'Pickup updated.';

  @override
  String get groupBuyRequestDelivery => 'Ask a neighbor to bring it';

  @override
  String groupBuyDeliveryPickup(String name) {
    return 'With $name, who organized the buy';
  }

  @override
  String get groupBuyDeliveryNotice => 'Everyone in the territory can see this request while it is open. Share the pickup place only with whoever accepts it.';

  @override
  String groupBuyItems(String items) {
    return 'In this round: $items.';
  }

  @override
  String get groupBuyNextItemsTitle => 'What comes in the next round?';

  @override
  String get groupBuyNextItemsHint => 'Pick as many as you like. What at least half of the voters choose comes next; if nothing gets there, the most voted.';

  @override
  String get groupBuyNextItemsJoinFirst => 'Join the buy to vote.';

  @override
  String get groupBuyNextItemsClosed => 'Voting in this round is over.';

  @override
  String get groupBuyNextItemsVotedMsg => 'Your vote was saved.';

  @override
  String get groupBuyNextItemsAsk => 'Ask what comes next';

  @override
  String get groupBuyNextItemsChange => 'Change the items to vote on';

  @override
  String get groupBuyNextItemsAskHint => 'List only what you can bring for the same price. Everyone who joined votes.';

  @override
  String get groupBuyNextItemsField => 'One item per line (2 to 10)';

  @override
  String get groupBuyNextItemsInvalid => 'Write 2 to 10 different items, one per line, up to 60 characters each.';

  @override
  String get groupBuyNextItemsSave => 'Open the vote';

  @override
  String get groupBuyNextItemsSavedMsg => 'Vote open to everyone who joined.';

  @override
  String get groupBuyNextItemsRemove => 'Remove the vote';

  @override
  String get groupBuyNextItemsRemovedMsg => 'Vote removed.';

  @override
  String groupBuyNextItemVotes(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$count votes',
      one: '1 vote',
      zero: 'no votes',
    );
    return '$_temp0';
  }

  @override
  String groupBuyNextItemsVoters(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$count people voted.',
      one: '1 person voted.',
      zero: 'Nobody has voted yet.',
    );
    return '$_temp0';
  }

  @override
  String get staysLead => 'Stays with people from the territory. You ask, the host approves, and payment is arranged directly with that person: the app does not charge for the stay yet.';

  @override
  String get staysTabExplore => 'Explore';

  @override
  String get staysTabTrips => 'Trips';

  @override
  String get staysTabHosting => 'Hosting';

  @override
  String get staysEmptyExplore => 'No stays here yet';

  @override
  String get staysEmptyExploreHint => 'When residents open their doors, stays show up here.';

  @override
  String get staysEmptyTrips => 'You have not requested any stay yet';

  @override
  String get staysEmptyHosting => 'You are not hosting yet';

  @override
  String get staysEmptyHostingHint => 'List a home, a room, a bed or a campsite. Only territory members see it.';

  @override
  String get stayHostCta => 'List a stay';

  @override
  String get stayOnlyResidents => 'Only verified residents can host. Visitors can request stays.';

  @override
  String get stayRequestsReceived => 'Requests received';

  @override
  String get stayNoRequestsReceived => 'No requests yet.';

  @override
  String get stayMyListings => 'My listings';

  @override
  String get stayKindWholeHome => 'Entire home';

  @override
  String get stayKindPrivateRoom => 'Private room';

  @override
  String get stayKindSharedRoom => 'Bed in shared room';

  @override
  String get stayKindCamping => 'Camping';

  @override
  String get stayPaused => 'Paused';

  @override
  String get stayNight => 'night';

  @override
  String get stayBook => 'Book';

  @override
  String stayGuestsUpTo(String count) {
    return 'up to ${count} guests';
  }

  @override
  String get stayStatusPending => 'Awaiting reply';

  @override
  String get stayStatusAccepted => 'Accepted';

  @override
  String get stayStatusDeclined => 'Declined';

  @override
  String get stayStatusCancelled => 'Cancelled';

  @override
  String stayGuestLabel(String name) {
    return 'Guest: ${name}';
  }

  @override
  String stayHostLabel(String name) {
    return 'Host: ${name}';
  }

  @override
  String stayNights(String count) {
    return '${count} nights';
  }

  @override
  String get stayGuests => 'Guests';

  @override
  String get stayTotal => 'Total';

  @override
  String get stayAccept => 'Accept';

  @override
  String get stayDecline => 'Decline';

  @override
  String get stayDeclineAsk => 'Decline this request? The guest will be notified.';

  @override
  String get stayCancel => 'Cancel stay';

  @override
  String get stayCancelAsk => 'Cancel this stay? The other person is notified and the dates become free.';

  @override
  String get stayAcceptedMsg => 'Stay accepted. The dates are now booked.';

  @override
  String get stayDeclinedMsg => 'Request declined.';

  @override
  String get stayCancelledMsg => 'Stay cancelled.';

  @override
  String get stayDatesTaken => 'Those nights are already booked. Pick other dates.';

  @override
  String get stayActionError => 'Could not finish. Try again.';

  @override
  String stayRequestSent(String name) {
    return 'Request sent. ${name} will reply.';
  }

  @override
  String get stayRequestConflict => 'The dates were taken or you already have a pending request here.';

  @override
  String get stayJourneyTitle => 'Book a stay';

  @override
  String get stayJourneySend => 'Send request';

  @override
  String get stayJourneyWhen => 'When are you coming?';

  @override
  String get stayJourneyWho => 'How many people?';

  @override
  String get stayJourneyReview => 'Review the request';

  @override
  String get stayCheckIn => 'Check-in';

  @override
  String get stayChangeDate => 'Change';

  @override
  String get stayNightsLabel => 'Nights';

  @override
  String get stayFewerNights => 'Fewer nights';

  @override
  String get stayMoreNights => 'More nights';

  @override
  String get stayFewerGuests => 'Fewer people';

  @override
  String get stayMoreGuests => 'More people';

  @override
  String stayCheckOutOn(String date) {
    return 'Check-out: ${date}';
  }

  @override
  String stayMinNights(String count) {
    return 'At least ${count} nights';
  }

  @override
  String get stayVerifiedResident => 'Verified resident';

  @override
  String get stayMessageLabel => 'Message to the host (optional)';

  @override
  String stayPaymentNotice(String name) {
    return 'Payment is arranged directly with ${name} (Pix or cash). The app does not charge for the stay yet.';
  }

  @override
  String get stayNewTitle => 'List a stay';

  @override
  String get stayEditTitle => 'Edit stay';

  @override
  String get stayTitleLabel => 'Stay name';

  @override
  String get stayDescriptionLabel => 'What the place is like';

  @override
  String get stayPriceLabel => 'Price per night';

  @override
  String get stayMaxGuestsLabel => 'How many people fit';

  @override
  String get stayMinNightsLabel => 'Minimum nights';

  @override
  String get stayRulesLabel => 'House rules (optional)';

  @override
  String get stayMapView => 'Map';

  @override
  String get stayListView => 'List';

  @override
  String get staySearchHere => 'Search this area';

  @override
  String get stayMapOne => '1 stay in this area';

  @override
  String stayMapCount(String count) {
    return '${count} stays in this area';
  }

  @override
  String get stayMapEmpty => 'No stays marked here. Move the map or see the list.';

  @override
  String get stayMapMore => 'There are more stays here. Zoom in to see them all.';

  @override
  String get staySearchCta => 'When and how many people?';

  @override
  String get staySearchDates => 'Use these dates';

  @override
  String get staySearchDatesHelp => 'Pick check-in and check-out';

  @override
  String get staySearchAnyDates => 'Any dates';

  @override
  String get staySearchBadDates => 'Pick 1 to 60 nights.';

  @override
  String get staySearchPerson => '1 person';

  @override
  String staySearchPeople(String count) {
    return '${count} people';
  }

  @override
  String get staySearchApply => 'See stays';

  @override
  String get staySearchClear => 'Clear search';

  @override
  String get staySearchEmpty => 'Nothing available for this search';

  @override
  String get staySearchEmptyHint => 'Change the dates, the number of people or what the place must have.';

  @override
  String get stayMapEmptySearch => 'Nothing available here for this search. Move the map or change the dates.';

  @override
  String get stayWhere => 'Location';

  @override
  String stayRegionGuest(String radius) {
    return 'Approximate area, within ${radius}. The exact spot is shown once your stay is accepted.';
  }

  @override
  String stayRegionHost(String radius) {
    return 'Only you see the exact spot. Guests see an area with a ${radius} radius.';
  }

  @override
  String get stayNoPlaceHost => 'Without a place on the map, this stay only appears in the list. Mark it under Edit.';

  @override
  String get stayPlaceLabel => 'Place on the map';

  @override
  String get stayPlaceHint => 'Mark it so people searching the map can find your stay.';

  @override
  String get stayMarkPlace => 'Mark on the map';

  @override
  String get stayChangePlace => 'Change the place';

  @override
  String get stayRemovePlace => 'Remove from the map';

  @override
  String get stayPickTitle => 'Where the stay is';

  @override
  String get stayPickHint => 'Move the map until the pin is on the spot.';

  @override
  String stayRadiusLabel(String radius) {
    return 'Area shown: ${radius} radius';
  }

  @override
  String get stayRadiusHint => 'Guests see a circle this size, shifted on purpose. Only guests with an accepted stay see the exact spot.';

  @override
  String get stayUsePoint => 'Use this place';

  @override
  String get stayLocationFailed => 'The stay was saved, but its place on the map was not. Try again under Edit.';

  @override
  String get stayPrivacyNote => 'Only guests with an accepted stay see the exact spot. You arrange arrival by message.';

  @override
  String get stayPublish => 'Publish stay';

  @override
  String get stayInvalidForm => 'Fill in the name and a valid nightly price.';

  @override
  String get stayCreated => 'Stay published.';

  @override
  String get staySaved => 'Changes saved.';

  @override
  String get stayAmenitiesTitle => 'What the place has';

  @override
  String get stayAmenitiesSearch => 'The place must have';

  @override
  String get stayAmenityWifi => 'Wi-Fi';

  @override
  String get stayAmenityKitchen => 'Kitchen';

  @override
  String get stayAmenityPets => 'Pets allowed';

  @override
  String get stayAmenityParking => 'Parking';

  @override
  String get stayAmenityWashing => 'Washing machine';

  @override
  String get stayAmenityAir => 'Air conditioning';

  @override
  String get stayAmenityStepFree => 'Step-free entrance';

  @override
  String get staySave => 'Save stay';

  @override
  String get stayUnsave => 'Remove from saved';

  @override
  String get staySavedMsg => 'Stay saved. Find it in Explore › Saved.';

  @override
  String get stayUnsavedMsg => 'Stay removed from saved.';

  @override
  String get staysSavedFilter => 'Saved';

  @override
  String get staysEmptySaved => 'No saved stays';

  @override
  String get staysEmptySavedHint => 'Tap the bookmark on a stay to keep it here. Only you can see it.';

  @override
  String get stayRules => 'House rules';

  @override
  String get stayBooked => 'Booked dates';

  @override
  String get stayNoBooked => 'No booked dates.';

  @override
  String get stayBlockDates => 'Block dates';

  @override
  String get stayBlockHelp => 'First and last blocked nights';

  @override
  String get stayBlocked => 'Blocked by you';

  @override
  String get stayUnblock => 'Free up';

  @override
  String get stayBlockedMsg => 'Dates blocked. Neighbors see them as booked.';

  @override
  String get stayUnblockedMsg => 'Dates freed.';

  @override
  String get stayBlockConflict => 'There is an accepted stay on those nights. Talk to the guest before blocking them.';

  @override
  String get stayEdit => 'Edit stay';

  @override
  String get stayPause => 'Pause stay';

  @override
  String get stayResume => 'Resume stay';

  @override
  String get stayPausedMsg => 'Stay paused. It no longer shows in the list.';

  @override
  String get stayResumedMsg => 'Stay resumed.';

  @override
  String get stayGuestsUpToOne => 'up to 1 guest';

  @override
  String get stayOneNight => '1 night';

  @override
  String get stayNoDates => 'No free dates in the next 12 months. Talk to the host.';

  @override
  String get stayCleaningLabel => 'Cleaning fee (optional)';

  @override
  String get stayCleaningHint => 'Charged once per stay, added to the total.';

  @override
  String get stayCleaning => 'Cleaning';

  @override
  String stayCleaningPlus(String price) {
    return '+ ${price} cleaning';
  }

  @override
  String get stayWeekPriceLabel => 'Price per night, 7 nights or more (optional)';

  @override
  String get stayMonthPriceLabel => 'Price per night, 28 nights or more (optional)';

  @override
  String get stayLongStayHint => 'Lower than the price per night. Applies to the whole stay.';

  @override
  String get stayLongStayInvalid => 'The price for longer stays must be lower than the price per night.';

  @override
  String stayPriceFromNights(String price, String nights) {
    return '${price} / night from ${nights} nights';
  }

  @override
  String get stayInstantLabel => 'Instant booking';

  @override
  String get stayInstantHint => 'With free dates, requests are accepted right away, without you replying.';

  @override
  String get stayInstantBadge => 'Instant booking';

  @override
  String get stayInstantNotice => 'This stay has instant booking: with free dates, your stay is confirmed right away.';

  @override
  String get stayInstantRulesHint => 'If you like, say when it applies. Requests that do not match wait for your reply.';

  @override
  String get stayInstantMaxNightsLabel => 'Up to how many nights (optional)';

  @override
  String get stayInstantNoticeLabel => 'Days in advance (optional)';

  @override
  String get stayInstantVerifiedLabel => 'Only for people with a verified identity';

  @override
  String get stayInstantRulesInvalid => 'For instant booking, use 1 to 60 nights and 1 to 180 days in advance.';

  @override
  String stayInstantOnlyFor(String rules, String name) {
    return 'Instant booking only for: ${rules}. Other requests wait for a reply from ${name}.';
  }

  @override
  String stayInstantRuleNights(String nights) {
    return 'stays of up to ${nights}';
  }

  @override
  String get stayInstantRuleNoticeOne => 'requests at least 1 day in advance';

  @override
  String stayInstantRuleNotice(String days) {
    return 'requests at least ${days} days in advance';
  }

  @override
  String get stayInstantRuleVerified => 'people with a verified identity';

  @override
  String stayInstantOutside(String name) {
    return 'This request is outside the instant booking rules: it waits for a reply from ${name}.';
  }

  @override
  String stayInstantIfVerified(String name) {
    return 'If your identity is verified, your stay is confirmed right away. If not, the request waits for a reply from ${name}.';
  }

  @override
  String get stayJourneyBook => 'Book';

  @override
  String stayBookedMsg(String name) {
    return 'Booking confirmed. ${name} was notified.';
  }

  @override
  String get stayInstructionsLabel => 'Arrival instructions (private)';

  @override
  String get stayInstructionsHint => 'Lock code, Wi-Fi, where to get the key. Only the confirmed guest sees it, from 2 days before check-in.';

  @override
  String get stayInstructionsTitle => 'Arrival instructions';

  @override
  String get stayCheckInAction => 'Check in';

  @override
  String get stayCheckOutAction => 'Check out';

  @override
  String get stayCheckOutAsk => 'Mark this stay as checked out? The other person is notified.';

  @override
  String get stayCheckedInMsg => 'Checked in. Enjoy your stay!';

  @override
  String get stayCheckedOutMsg => 'Checked out.';

  @override
  String get stayStatusInStay => 'Staying now';

  @override
  String get stayStatusFinished => 'Completed';

  @override
  String get demandFilterAll => 'All';

  @override
  String get demandFilterNeeds => 'Needs';

  @override
  String get demandFilterOffers => 'Offers';

  @override
  String get demandFilterOpen => 'Filter';

  @override
  String get demandFilterTitle => 'Filter requests';

  @override
  String get demandFilterCategory => 'Category';

  @override
  String get demandFilterCategoryHint => 'As written in the request, e.g. Garden';

  @override
  String get demandFilterMaxValue => 'Up to';

  @override
  String get demandFilterDeadline => 'Deadline';

  @override
  String get demandFilterAnyDeadline => 'Any';

  @override
  String demandFilterWithinDays(String days) {
    return 'Next $days days';
  }

  @override
  String get demandNeededByLabel => 'Needed by when? (optional)';

  @override
  String get demandNoDeadline => 'No deadline';

  @override
  String get demandFilterApply => 'Show results';

  @override
  String get demandsEmptyFiltered => 'Nothing matches these filters.';

  @override
  String get demandsEmptyFilteredHint => 'Change or clear the filters to see more.';

  @override
  String get demandOfferBadge => 'Offer';

  @override
  String get demandDirectionNeed => 'I need';

  @override
  String get demandDirectionOffer => 'I offer';

  @override
  String get demandNewOfferTitle => 'New offer';

  @override
  String get demandOfferTitleLabel => 'What do you offer?';

  @override
  String get demandPriceLabel => 'Price (optional)';

  @override
  String get demandNoInterested => 'No one yet';

  @override
  String get demandOneInterested => '1 interested';

  @override
  String demandInterestedCount(String count) {
    return '${count} interested';
  }

  @override
  String get demandInterestedTitle => 'Interested';

  @override
  String get demandYourInterest => 'Your interest';

  @override
  String get demandInterest => 'I\'m interested';

  @override
  String get demandInterestHint => 'Say what you need; the person who offered chooses who to arrange with.';

  @override
  String get demandInterestMessageLabel => 'What you need';

  @override
  String get demandInterestSend => 'Send interest';

  @override
  String get demandInterestSent => 'Interest sent.';

  @override
  String get demandPublishOffer => 'Publish offer';

  @override
  String demandOfferPriceTerms(String amount) {
    return 'For ${amount}';
  }

  @override
  String get mediaSectionTitle => 'Photos and videos';

  @override
  String get mediaSectionHint => 'The first photo is the cover. Up to 10, with 1 video.';

  @override
  String get mediaAdd => 'Add';

  @override
  String get mediaPickPhotos => 'Choose photos';

  @override
  String get mediaPickVideo => 'Choose a video';

  @override
  String get mediaTakePhoto => 'Take a photo';

  @override
  String get mediaRemove => 'Remove';

  @override
  String get mediaMakeCover => 'Use as cover';

  @override
  String get mediaCoverBadge => 'Cover';

  @override
  String get mediaVideo => 'Video';

  @override
  String get mediaTooMany => 'Up to 10 photos and videos.';

  @override
  String get mediaOneVideo => 'Only 1 video per post.';

  @override
  String get mediaVideoTooBig => 'The video is over 50 MB. Choose a shorter one.';

  @override
  String get mediaSaveFailed => 'Saved, but the photos did not upload. Try again by editing.';

  @override
  String get mediaVideoFailed => 'Could not play the video.';

  @override
  String get mediaClose => 'Close';

  @override
  String get mediaOpen => 'View photos and videos';

  @override
  String get mediaEdit => 'Photos and videos';

  @override
  String get mediaSave => 'Save photos';

  @override
  String get mediaSaved => 'Photos updated.';

  @override
  String mediaPosition(String current, String total) {
    return '${current} of ${total}';
  }

  @override
  String get receivingTitle => 'Get paid through Arah';

  @override
  String get receivingLead => 'Tell us where the money from what you sell, host or organize goes. Arah pays it out, minus the territory fee, to your Pix key.';

  @override
  String get receivingSettingsDetail => 'Where the money from your sales goes';

  @override
  String get receivingStatusActive => 'Ready to get paid';

  @override
  String get receivingStatusPending => 'Under review';

  @override
  String get receivingStatusPendingBody => 'Your details are saved. We will let you know when you can get paid through the app.';

  @override
  String get receivingStatusRejected => 'Not approved';

  @override
  String get receivingStatusRejectedBody => 'Check your details and send them again.';

  @override
  String get receivingHolderLabel => 'Account holder name';

  @override
  String get receivingPerson => 'Individual';

  @override
  String get receivingCompany => 'Business';

  @override
  String get receivingCpfLabel => 'CPF';

  @override
  String get receivingCnpjLabel => 'CNPJ';

  @override
  String get receivingDocumentHint => 'Type it again to save';

  @override
  String get receivingPixTypeLabel => 'Pix key type';

  @override
  String get receivingPixKeyLabel => 'Pix key';

  @override
  String get receivingPixEmail => 'Email';

  @override
  String get receivingPixPhone => 'Mobile';

  @override
  String get receivingPixRandom => 'Random';

  @override
  String get receivingSave => 'Save';

  @override
  String get receivingSaved => 'Payout details saved.';

  @override
  String get receivingInvalidName => 'Enter the account holder name.';

  @override
  String get receivingInvalidCpf => 'Invalid CPF.';

  @override
  String get receivingInvalidCnpj => 'Invalid CNPJ.';

  @override
  String get receivingInvalidPix => 'Invalid Pix key for this type.';

  @override
  String get receivingPrivacy => 'Your document is stored securely and only shown masked.';

  @override
  String get receivingSetupCta => 'Set up payouts';

  @override
  String receivingPixFromDocument(String document) {
    return 'Leave blank to use the ${document} above';
  }

  @override
  String receivingDocumentCurrent(String masked) {
    return 'On file: ${masked}. Type it again to save.';
  }

  @override
  String get tradesLead => 'Trade what you have for what you need, without money. Say what you give and what you want; neighbors propose.';

  @override
  String get tradesTabOpen => 'Open';

  @override
  String get tradesTabMine => 'My trades';

  @override
  String get tradeNew => 'Propose a trade';

  @override
  String get tradeNewTitle => 'New trade';

  @override
  String get tradeTitleLabel => 'What do you give?';

  @override
  String get tradeWantsLabel => 'What do you want in return?';

  @override
  String get tradeWantsHint => 'E.g. herb seedlings, help in the garden';

  @override
  String get tradeWantsRequired => 'Say what you want in return.';

  @override
  String get tradePublish => 'Publish trade';

  @override
  String get tradeCreated => 'Trade published.';

  @override
  String get tradeProposalsTitle => 'Proposals';

  @override
  String get tradeYourProposal => 'Your proposal';

  @override
  String get tradePropose => 'Propose a trade';

  @override
  String get tradeProposeHint => 'Say what you give in return. The author picks a proposal.';

  @override
  String get tradeProposalMessageLabel => 'What you offer in return';

  @override
  String get tradeProposalSend => 'Send proposal';

  @override
  String get tradeProposalSent => 'Proposal sent.';

  @override
  String get tradesEmptyOpen => 'No open trades yet.';

  @override
  String get tradesEmptyOpenHint => 'Start by proposing one: what you have spare may be what a neighbor needs.';

  @override
  String get tradesEmptyMine => 'You have not proposed trades yet.';

  @override
  String get tradeMatchesTitle => 'Good matches for your trade';

  @override
  String get tradeMatchBoth => 'Works both ways: gives what you want and wants what you give';

  @override
  String get tradeMatchGives => 'Gives what you want';

  @override
  String get tradeMatchWants => 'Wants what you give';

  @override
  String get tradeOnlyResidents => 'Only residents publish trades. Visitors can propose.';

  @override
  String get tradeProposeShort => 'Propose';

  @override
  String get tradeBadge => 'Trade';

  @override
  String tradeWants(String wants) {
    return 'wants: ${wants}';
  }

  @override
  String demandPostedBy(String name) {
    return 'Posted by ${name}';
  }

  @override
  String get tradeCancel => 'Cancel trade';

  @override
  String get demandCancelOffer => 'Close offer';

  @override
  String get deliveriesLead => 'Ask a neighbor to carry something within the territory, or make deliveries yourself. The fee is agreed with the courier.';

  @override
  String get deliveriesTabMine => 'Requests';

  @override
  String get deliveriesTabOpen => 'Deliver';

  @override
  String get deliveriesTabRuns => 'Runs';

  @override
  String get deliveryRequest => 'Request a delivery';

  @override
  String get deliveryNewTitle => 'New delivery';

  @override
  String get deliveryPickupLabel => 'Pick up at';

  @override
  String get deliveryDropoffLabel => 'Deliver to';

  @override
  String get deliveryDescriptionLabel => 'What is being carried';

  @override
  String get deliverySizeSmall => 'Small';

  @override
  String get deliverySizeMedium => 'Medium';

  @override
  String get deliverySizeLarge => 'Large (car)';

  @override
  String get deliveryFeeLabel => 'How much you pay the courier (optional)';

  @override
  String get deliveryFeeToAgree => 'To be agreed';

  @override
  String get deliveryInvalidForm => 'Fill in pickup, drop-off and what is being carried.';

  @override
  String get deliveryCreated => 'Request sent to couriers.';

  @override
  String get deliveryStatusOpen => 'Waiting for a courier';

  @override
  String get deliveryStatusAccepted => 'Courier on the way';

  @override
  String get deliveryStatusPickedUp => 'Picked up';

  @override
  String get deliveryStatusDelivered => 'Delivered';

  @override
  String get deliveryStatusCancelled => 'Cancelled';

  @override
  String get deliveryAccept => 'Accept delivery';

  @override
  String get deliveryPickUp => 'Picked up';

  @override
  String get deliveryDeliver => 'Delivered';

  @override
  String get deliveryRelease => 'I cannot go';

  @override
  String get deliveryCancel => 'Cancel delivery';

  @override
  String get deliveryCancelConfirm => 'The courier, if any, will be notified.';

  @override
  String get deliveryDone => 'Done.';

  @override
  String get deliveryTalk => 'Message';

  @override
  String get deliveryBecomeCourier => 'I want to deliver';

  @override
  String get deliveryCourierLead => 'Couriers receive the territory requests and choose which to take.';

  @override
  String get deliveryCourierTitle => 'How do you deliver?';

  @override
  String get deliveryVehicleOnFoot => 'On foot';

  @override
  String get deliveryVehicleBicycle => 'Bicycle';

  @override
  String get deliveryVehicleMotorcycle => 'Motorcycle';

  @override
  String get deliveryVehicleCar => 'Car';

  @override
  String get deliveryAvailable => 'Available for deliveries';

  @override
  String get deliveryCourierSaved => 'Done: you will receive requests.';

  @override
  String get deliveryCourierOff => 'You are unavailable. Turn it on to see and take requests.';

  @override
  String get deliveryOnlyResidentsDeliver => 'Only residents can deliver.';

  @override
  String get deliveriesEmptyMine => 'You have not requested deliveries yet.';

  @override
  String get deliveriesEmptyOpen => 'No requests waiting for a courier.';

  @override
  String get deliveriesEmptyRuns => 'You have not made deliveries yet.';

  @override
  String get deliveryAsCourierSettings => 'Adjust';

  @override
  String get deliveryShareLocation => 'Show where I am';

  @override
  String deliveryShareLocationDetail(String name) {
    return 'Only ${name} sees it, while this screen is open. Turning it off erases it.';
  }

  @override
  String get deliveryLocationUnavailable => 'We could not tell where you are. Check that location is on and allowed for Arah.';

  @override
  String get deliveryStopLocationFailed => 'We could not stop showing where you are. Try again.';

  @override
  String deliveryCourierWhere(String name) {
    return 'Where ${name} is';
  }

  @override
  String deliveryCourierSeen(String when) {
    return 'Last position: ${when}';
  }

  @override
  String get deliveryTimeline => 'Progress';

  @override
  String get deliveryRequestedAt => 'Requested';

  @override
  String get deliverySize => 'Size';

  @override
  String get deliveryFee => 'Fee';

  @override
  String get deliveryWaitingCourier => 'The territory couriers were notified.';

  @override
  String deliveryCourierLine(String name) {
    return 'Courier: ${name}';
  }

  @override
  String deliveryRequesterLine(String name) {
    return 'Requested by ${name}';
  }

  @override
  String get reportDemand => 'Report request';

  @override
  String get reportOffer => 'Report offer';

  @override
  String get reportTrade => 'Report trade';

  @override
  String get reportStay => 'Report stay';

  @override
  String get reportGroupBuy => 'Report group buy';

  @override
  String get reportDelivery => 'Report delivery';

  @override
  String get reportTargetPost => 'Post';

  @override
  String get reportTargetUser => 'Person';

  @override
  String get reportTargetDemand => 'Request or offer';

  @override
  String get reportTargetStay => 'Stay';

  @override
  String get reportTargetGroupBuy => 'Group buy';

  @override
  String get reportTargetDelivery => 'Delivery';

  @override
  String moderationReportTitle(String target, String label) {
    return '${target}: ${label}';
  }

  @override
  String moderationReportReason(String reason) {
    return 'Reason: ${reason}';
  }

  @override
  String get errorSave => 'Couldn\'t save. Please try again.';

  @override
  String get understood => 'Got it';

  @override
  String get walletTitle => 'Wallet';

  @override
  String get walletMembersOnly => 'Wallet is for members only';

  @override
  String get walletMembersOnlyHint => 'Join the territory as a resident or visitor to have a wallet here.';

  @override
  String walletCurrencyOf(String currency, String territory) {
    return '${currency} of ${territory}';
  }

  @override
  String get walletSend => 'Send';

  @override
  String get walletReceive => 'Receive';

  @override
  String get walletTopUp => 'Add';

  @override
  String get walletTopUpSoonTitle => 'Add with reais: coming soon';

  @override
  String get walletTopUpSoonBody => 'For now the currency comes from community credits that curators give for contributions, and it circulates between neighbors. Buying with reais will come once the model is settled.';

  @override
  String get walletGiveCredits => 'Give community credits';

  @override
  String walletCreditLeft(String amount) {
    return '${amount} left to give this month';
  }

  @override
  String walletInCirculation(String amount) {
    return '${amount} in the territory';
  }

  @override
  String walletCreditedThisMonth(String credited, String cap) {
    return 'This month\'s credits: ${credited} of ${cap}';
  }

  @override
  String get walletSeeCredits => 'See the public list of credits';

  @override
  String get walletMovements => 'Activity';

  @override
  String get walletNoMovements => 'Nothing here yet';

  @override
  String get walletNoMovementsHint => 'When you send, receive or earn credits, it shows up here.';

  @override
  String get walletEntryCredit => 'Community credit';

  @override
  String walletEntryCreditBy(String name) {
    return 'given by ${name}';
  }

  @override
  String get walletEntryReversal => 'Reversal';

  @override
  String walletEntryReceivedFrom(String name) {
    return 'Received from ${name}';
  }

  @override
  String walletEntrySentTo(String name) {
    return 'Sent to ${name}';
  }

  @override
  String walletSendTitle(String currency) {
    return 'Send ${currency}';
  }

  @override
  String get walletHowMuch => 'How much do you want to send?';

  @override
  String walletAvailable(String amount) {
    return 'Available: ${amount}';
  }

  @override
  String get walletOverBalance => 'The amount is more than your balance.';

  @override
  String walletOtherAmount(String max) {
    return 'Other amount (up to ${max})';
  }

  @override
  String get walletToWhom => 'To whom?';

  @override
  String get walletSearchPerson => 'Search by name';

  @override
  String get walletNoPeople => 'No one found in the territory.';

  @override
  String get walletResident => 'Resident';

  @override
  String get walletVisitor => 'Visitor';

  @override
  String get walletNoteLabel => 'Note (optional)';

  @override
  String get walletNote => 'Note';

  @override
  String get walletConfirmTitle => 'Check before confirming';

  @override
  String walletToName(String name) {
    return 'to ${name}';
  }

  @override
  String get walletStaysInTerritory => 'The currency only circulates within this territory.';

  @override
  String get walletConfirmSend => 'Confirm send';

  @override
  String walletSent(String amount, String name) {
    return '${amount} sent to ${name}';
  }

  @override
  String get walletInsufficient => 'Insufficient balance.';

  @override
  String get walletRecipientGone => 'This person is no longer in the territory.';

  @override
  String get walletSendError => 'Couldn\'t complete it. Please try again.';

  @override
  String get walletUnconfirmed => 'We couldn\'t tell whether it went through. Try again: nothing is recorded twice.';

  @override
  String walletReceiveTitle(String currency) {
    return 'Receive ${currency}';
  }

  @override
  String get walletReceiveLead => 'Show the QR or share the link: whoever opens it starts a transfer to you.';

  @override
  String get walletQrLabel => 'QR to receive';

  @override
  String get walletReceiver => 'Receiver';

  @override
  String get walletLabel => 'Wallet';

  @override
  String get walletCurrentBalance => 'Current balance';

  @override
  String get walletCopyLink => 'Copy link';

  @override
  String get walletLinkCopied => 'Link copied';

  @override
  String get walletCreditsTitle => 'Community credits';

  @override
  String walletCreditsLead(String currency) {
    return 'Every ${currency} starts here: credits curators give for contributions to the territory, with the reason, visible to all members.';
  }

  @override
  String get walletGiveCredit => 'Give credit';

  @override
  String get walletCapReached => 'This month\'s credit limit has been reached.';

  @override
  String get walletNoCredits => 'No credits yet';

  @override
  String get walletNoCreditsHint => 'When curators recognize a contribution, it shows up here.';

  @override
  String get walletCreditToWhom => 'Who contributed?';

  @override
  String get walletCreditHowMuch => 'How much and why?';

  @override
  String get walletCreditReason => 'Reason';

  @override
  String get walletCreditReasonHint => 'E.g.: beach clean-up effort';

  @override
  String get walletAmount => 'Amount';

  @override
  String get walletCreditIsPublic => 'This credit goes on the public list, with the reason and your name.';

  @override
  String get walletConfirmCredit => 'Give credit';

  @override
  String walletCreditGiven(String amount, String name) {
    return '${amount} to ${name}';
  }

  @override
  String get walletCuratorsOnly => 'Only curators can do this.';

  @override
  String get walletSettingsTitle => 'Currency settings';

  @override
  String get walletSettingsDefaults => 'The territory uses the default values. Adjust what makes sense for the community.';

  @override
  String get walletSettingsCustomized => 'Curators have already adjusted this territory’s currency.';

  @override
  String get walletSettingsCurrency => 'Currency';

  @override
  String get walletSettingsName => 'Name';

  @override
  String get walletSettingsSymbol => 'Symbol';

  @override
  String get walletSettingsLimits => 'Limits';

  @override
  String get walletSettingsMonthlyCap => 'Monthly credit limit';

  @override
  String get walletSettingsMonthlyCapHint => '0 = curators create no currency.';

  @override
  String get walletSettingsMaxTransfer => 'Maximum per transfer';

  @override
  String get walletSettingsMaxCredit => 'Maximum per credit';

  @override
  String get walletSettingsShortcuts => 'Amount shortcuts';

  @override
  String get walletSettingsTransferPresets => 'Send shortcuts';

  @override
  String get walletSettingsCreditPresets => 'Give credit shortcuts';

  @override
  String get walletSettingsPresetsHint => 'Up to 6 values separated by commas, within the maximum.';

  @override
  String get walletSettingsNameInvalid => 'The name must have 1 to 40 characters.';

  @override
  String get walletSettingsSymbolInvalid => 'The symbol must have 1 to 6 characters.';

  @override
  String get walletSettingsAmountsInvalid => 'Maximums must be at least 1 (the limit can be 0).';

  @override
  String get walletSettingsPresetsInvalid => 'Use up to 6 shortcuts, each within the maximum.';

  @override
  String get walletSettingsSaved => 'Settings saved';

  @override
  String get walletRulesTitle => 'Currency rules';

  @override
  String get walletRulesSee => 'See the currency rules';

  @override
  String get walletRulesNow => 'What applies today';

  @override
  String get walletRulesHistory => 'What has changed';

  @override
  String get walletRulesNoHistory => 'No changes recorded';

  @override
  String get walletRulesNoHistoryHint => 'When curators change a rule, what changed and who changed it shows up here.';

  @override
  String walletRulesChange(String rule, String from, String to) {
    return '${rule}: from ${from} to ${to}';
  }

  @override
  String get walletRulesNoPresets => 'none';

  @override
  String get fundTitle => 'Common fund';

  @override
  String get fundSee => 'See how much it has and what it was used for';

  @override
  String get fundLead => 'Everyone puts in what they want, and curators use it to support someone in the territory. Everything that goes out is visible to members, with the reason.';

  @override
  String get fundBalance => 'In the fund now';

  @override
  String fundMyBalance(String amount) {
    return 'Your balance: ${amount}';
  }

  @override
  String get fundContribute => 'Add to the fund';

  @override
  String get fundContributeTitle => 'How much do you want to add?';

  @override
  String get fundContributePrivate => 'The list shows only the amount, not your name.';

  @override
  String fundContributed(String amount) {
    return 'You added ${amount} to the common fund';
  }

  @override
  String get fundAllocate => 'Support someone';

  @override
  String get fundToWhom => 'Who will receive the support?';

  @override
  String get fundHowMuch => 'How much and what for?';

  @override
  String fundAvailable(String amount) {
    return 'In the fund: ${amount}';
  }

  @override
  String get fundPurpose => 'What for';

  @override
  String get fundPurposeHint => 'E.g.: roof repair after the storm';

  @override
  String get fundIsPublic => 'All members see this support: the amount, the reason, who receives it and your name.';

  @override
  String get fundConfirm => 'Confirm support';

  @override
  String get fundNotEnough => 'The fund no longer has this amount.';

  @override
  String get fundMovements => 'What came in and went out';

  @override
  String get fundEmpty => 'Nothing in the fund yet';

  @override
  String get fundEmptyHint => 'The first contribution shows up here.';

  @override
  String get fundEntryIn => 'Contribution';

  @override
  String get fundEntryMine => 'Your contribution';

  @override
  String fundEntryOut(String name) {
    return 'Support for ${name}';
  }

  @override
  String fundEntryReleasedBy(String name) {
    return 'released by ${name}';
  }

  @override
  String get walletEntryFundIn => 'Added to the common fund';

  @override
  String get walletEntryFundOut => 'Support from the common fund';
  String get foundingTitle => 'Found the territory';

  @override
  String get foundingUseLocation => 'Use my location';

  @override
  String get foundingGoToTerritory => 'Go to the territory';

  @override
  String get foundingCopyInvite => 'Copy invite for neighbors';

  @override
  String foundingInviteText(String territory) {
    return 'I just founded ${territory} on Arah, our territory app. Download it and join: let\'s look after this place together.';
  }

  @override
  String get foundingInviteCopied => 'Invite copied. Send it to people who live here.';

  @override
  String get foundingNoLocation => 'We could not get your location. Turn on location and try again.';

  @override
  String foundingOutside(String territory) {
    return 'Your location is outside ${territory}. To found it, you need to be in the territory.';
  }

  @override
  String foundingTaken(String territory) {
    return 'Someone already founded ${territory}. Ask to live here through the residency confirmation.';
  }
  @override
  String foundingTakenTitle(String territory) {
    return '$territory has already been founded';
  }

  @override
  String get foundingDisabled => 'Territory founding is turned off right now.';

  @override
  String get foundingError => 'Could not found the territory now. Try again.';

  @override
  String foundingIntroTitle(String territory) {
    return 'Be the first person in ${territory}';
  }

  @override
  String get foundingIntroLead => 'Nobody lives here on Arah yet. Whoever founds it opens the way for the neighbors.';

  @override
  String get foundingPointLocation => 'You confirm by location that you are inside the territory.';

  @override
  String get foundingPointCurator => 'You become a verified resident and look after provisional curation: you approve the next residents and moderation.';

  @override
  String foundingPointUntil(String goal, String days) {
    return 'Provisional curation lasts until the territory has ${goal} or for ${days}.';
  }

  @override
  String get foundingPointElection => 'Then residents elect the curators. Until then, you keep looking after it.';

  @override
  String get foundingOneResident => '1 resident';

  @override
  String foundingResidentsCount(String value) {
    return '$value residents';
  }
  @override
  String get foundingOneDay => '1 day';

  @override
  String foundingDaysCount(String value) {
    return '$value days';
  }

  @override
  String get foundingNotForYou => 'You cannot found this territory (for example, if you already live in another one).';

  @override
  String get foundingConfirmTitle => 'Confirm you are here';

  @override
  String foundingConfirmLead(String territory) {
    return 'We will use your location once to check that you are in ${territory}.';
  }

  @override
  String get foundingPrivacy => 'Your exact location is not visible to anyone.';

  @override
  String foundingWelcomeTitle(String territory) {
    return 'You founded ${territory}!';
  }

  @override
  String foundingWelcomeBody(String goal, String days) {
    return 'Now invite the people who live here. You look after curation until we reach ${goal} or for ${days}; then the community elects who looks after it.';
  }

  @override
  String foundingProgress(String count, String goal) {
    return '${count} of ${goal} residents';
  }

  @override
  String foundingBannerOpenTitle(String territory) {
    return 'Nobody has founded ${territory} yet';
  }

  @override
  String get foundingBannerOpenBody => 'Live here? Be the first person.';

  @override
  String foundingBannerFounderTitle(String territory) {
    return 'You founded ${territory}';
  }

  @override
  String foundingBannerUntil(String date) {
    return 'you moderate until ${date}';
  }

  @override
  String foundingBannerFormingTitle(String territory) {
    return '${territory} is forming';
  }

  @override
  String foundingBannerBy(String name) {
    return 'founded by ${name}';
  }

  @override
  String foundingBannerElectionTitle(String territory) {
    return 'Time to elect the curators of ${territory}';
  }

  @override
  String get foundingBannerElectionFounder => 'The founding is over. Open the curators election in Votes.';

  @override
  String get foundingBannerElectionMember => 'The founding is over. Residents will elect who looks after curation.';

  @override
  String get votingTypeCuratorElection => 'Curators election';

  @override
  String get curatorElectionHint => 'When it closes, the most voted people become curators of the territory. In a founding territory, the election ends the founder\'s provisional curation if they are not elected.';

  @override
  String get fiscalTitle => 'Tax registration';

  @override
  String get fiscalStatusMissing => 'Not sent yet';

  @override
  String get fiscalStatusPending => 'Under review';

  @override
  String get fiscalStatusApproved => 'Approved';

  @override
  String get fiscalStatusRejected => 'Rejected: fix and resend';

  @override
  String get fiscalLeadRequired => 'This territory requires stores to register for tax purposes. Send your CPF or CNPJ: after review, your store can list products and get paid through the app.';

  @override
  String get fiscalLeadOptional => 'Your tax details are kept for when the territory starts requiring them.';

  @override
  String get fiscalPendingBody => 'We got your registration. We will let you know when the review is done.';

  @override
  String get fiscalApprovedBody => 'Registration approved: your store can sell in this territory.';

  @override
  String fiscalRejectedBody(String reason) {
    return 'Registration rejected: ${reason}. Fix it and send again.';
  }

  @override
  String get fiscalDocument => 'Document';

  @override
  String get fiscalCpf => 'CPF';

  @override
  String get fiscalCnpj => 'CNPJ';

  @override
  String get fiscalFullName => 'Full name';

  @override
  String get fiscalLegalName => 'Legal name';

  @override
  String get fiscalRegime => 'Tax regime';

  @override
  String get fiscalRegimePessoaFisica => 'Individual';

  @override
  String get fiscalRegimeMei => 'MEI (micro-entrepreneur)';

  @override
  String get fiscalRegimeSimples => 'Simples Nacional';

  @override
  String get fiscalRegimePresumido => 'Presumed profit';

  @override
  String get fiscalRegimeReal => 'Actual profit';

  @override
  String get fiscalWhere => 'Where the store pays service tax';

  @override
  String get fiscalIbge => 'Municipality IBGE code';

  @override
  String get fiscalIbgeHint => '7 digits. Prefilled with the territory municipality.';

  @override
  String get fiscalCnae => 'Main CNAE (optional)';

  @override
  String get fiscalCnaeHint => '7 digits, as on the CNPJ card.';

  @override
  String get fiscalPrivacy => 'Only you and the review team see these details. They are not shown on the store.';

  @override
  String get fiscalSend => 'Send for review';

  @override
  String get fiscalResend => 'Update and send again';

  @override
  String get fiscalSent => 'Registration sent for review';

  @override
  String get fiscalInvalidCpf => 'Check the CPF: the digits do not match.';

  @override
  String get fiscalInvalidCnpj => 'Check the CNPJ: the digits do not match.';

  @override
  String get fiscalInvalidName => 'Enter the name or legal name.';

  @override
  String get fiscalInvalidIbge => 'The municipality code has 7 digits.';

  @override
  String get fiscalInvalidCnae => 'The CNAE has 7 digits.';

  @override
  String get fiscalLoadError => 'Could not load. Tap to try again.';

  @override
  String territoryProposalTitle(String name) {
    return 'Territory proposal: ${name}';
  }

  @override
  String territoryProposalPlace(String place) {
    return 'Drawn on the map in ${place}';
  }

  @override
  String get territoryProposalTypeLabel => 'Territory proposal';

  @override
  String signalScore(String score) {
    return 'score $score';
  }
  @override
  String get signalReviewTypeLabel => 'External signal';

  @override
  String get signalNoValidity => 'no expiry given';

  @override
  String signalValidUntil(String date) {
    return 'valid until $date';
  }
  @override
  String signalSource(String source) {
    return 'Source: $source';
  }
  @override
  String get signalPublished => 'Alert published in the territory';

  @override
  String get signalAlreadyReviewed => 'Someone else on the curation team already decided this signal';

  @override
  String get signalDecisionTitle => 'Decide signal';

  @override
  String get signalApprove => 'Approve';

  @override
  String get signalAdjust => 'Adjust';

  @override
  String get signalTitleLabel => 'Title';

  @override
  String get signalSummaryLabel => 'Summary';

  @override
  String get signalSeverityLabel => 'Severity';

  @override
  String get signalSeverityInfo => 'Info';

  @override
  String get signalSeverityWatch => 'Watch';

  @override
  String get signalSeverityWarning => 'Warning';

  @override
  String get signalSeverityEmergency => 'Emergency';

  @override
  String get signalValidFor => 'The signal has no expiry. Valid for:';

  @override
  String signalHours(String hours) {
    return '$hours h';
  }
  @override
  String get signalNotesOptional => 'Comment (optional)';

  @override
  String get signalNotesRequired => 'Justification (required)';

  @override
  String get signalJustificationRequired => 'Write the justification';

  @override
  String get signalKeepValidity => 'Keep';

  @override
  String get signalTextRequired => 'Don\'t leave the title or the summary blank';

  @override
  String get signalValidForAdjust => 'Validity:';

  @override
  String get signalPublish => 'Publish in the territory';

  @override
  String get intelligenceAlertTitle => 'Territory alert';

  @override
  String get intelligenceAlertLoadError => 'Couldn\'t load the alert';

  @override
  String get intelligenceAlertNotFound => 'Alert not found';

  @override
  String get intelligenceUpdateAdded => 'Update published';

  @override
  String get intelligenceAddUpdate => 'Add update';

  @override
  String get intelligenceUpdateHint => 'What changed?';

  @override
  String get intelligenceResolve => 'End the alert (removes it from feed and map)';

  @override
  String get intelligenceActive => 'Active';

  @override
  String get intelligenceEnded => 'Ended';

  @override
  String get intelligenceAutoPublished => 'Auto-published';

  @override
  String get intelligenceTimeline => 'TIMELINE';

  @override
  String get intelligenceKindPublished => 'Published';

  @override
  String get intelligenceKindUpdate => 'Update';

  @override
  String get intelligenceKindResolved => 'Ended';

  @override
  String get intelligenceKindExpired => 'Expired';

  @override
  String get intelligenceOpenAlert => 'See alert, source and updates';

  @override
  String get featureIntelligence => 'Territorial intelligence';

  @override
  String get featureIntelligenceDetail => 'Alerts from external sources (weather, disasters) reach curators for approval before publishing';

  @override
  String get intelligencePolicyTitle => 'Intelligence policy';

  @override
  String get intelligencePolicyLead => 'Alerts from external sources (weather, disasters) go through the curators before reaching everyone, except for categories the territory chooses to publish without review. Here the territory decides what comes in, how fast curators decide and who gets notified.';

  @override
  String get intelligencePolicyLoadError => 'Couldn\'t load the policy.';

  @override
  String get intelligencePolicyReadOnly => 'Only curators change the policy. You can see how it is set.';

  @override
  String get intelligencePolicyDefault => 'Using the pilot model (not adjusted by the territory yet).';

  @override
  String get intelligencePolicyCategories => 'What comes in';

  @override
  String get intelligencePolicyCategoriesHint => 'A category that is off is ignored: it never reaches the queue.';

  @override
  String get intelligenceCategoryClima => 'Weather';

  @override
  String get intelligenceCategoryDesastre => 'Disasters';

  @override
  String get intelligenceCategoryInfraestrutura => 'Infrastructure (water, power, roads)';

  @override
  String get intelligenceCategoryDeslocamento => 'Displacement and traffic';

  @override
  String get intelligenceCategorySaude => 'Health';

  @override
  String get intelligenceCategoryNoticias => 'News';

  @override
  String get intelligenceCategoryOutros => 'Other';

  @override
  String get intelligenceCategorySensitive => 'Sensitive: always reviewed by curators';

  @override
  String get intelligencePolicyQueue => 'Curators\' queue';

  @override
  String get intelligencePolicyThresholdHint => 'Signals below this score are recorded but don\'t ask for a decision.';

  @override
  String get intelligencePolicySla => 'Time to decide';

  @override
  String get intelligencePolicyNotify => 'Notify people from';

  @override
  String get intelligencePolicyNotifyHint => 'Below this, the alert shows in the feed and on the map, without a notification.';

  @override
  String get intelligencePolicyAuto => 'Publish without review';

  @override
  String get intelligencePolicyAutoHint => 'Publishes right away, labelled "published automatically". Use only for official, objective sources.';

  @override
  String get intelligencePolicyAutoEmpty => 'No enabled category can publish on its own.';

  @override
  String get intelligencePolicySave => 'Save policy';

  @override
  String get intelligencePolicySaved => 'Policy saved.';

  @override
  String get intelligencePolicySaveError => 'Couldn\'t save the policy.';

  @override
  String get intelligencePolicyHistory => 'Changes';

  @override
  String get intelligencePolicyNoChanges => 'No changes yet.';

  @override
  String get intelligenceOpsTitle => 'Operations (admin)';

  @override
  String get intelligenceOpsEmergency => 'Emergency off';

  @override
  String get intelligenceOpsEmergencyDetail => 'Stops fetching signals on every instance, right away.';

  @override
  String get intelligenceOpsIngestOff => 'Signal fetching is turned off in the server configuration.';

  @override
  String get intelligenceOpsNeverRun => 'hasn\'t fetched yet';

  @override
  String get intelligenceOpsLoadError => 'Couldn\'t read the providers\' status.';

  @override
  String get intelligenceScenario => 'Create demo signals';

  @override
  String get intelligenceScenarioDetail => 'Creates 3 fictitious signals over the territory and sends them to the queue, to test the whole flow. The source says they are fictitious.';

  @override
  String get intelligenceVerifiedAlerts => 'Verified alerts';

  @override
  String get intelligenceVerifiedAlertsHint => 'From external sources: approved by curators or published automatically under the territory policy (labelled).';

  @override
  String get intelligenceVerifiedAlertsLoadError => 'Couldn\'t load the verified alerts. Tap to try again.';

  @override
  String get featureIntelligencePolicyDetail => 'What comes in, curators\' deadline and who gets notified';

  @override
  String intelligencePolicyThreshold(String value) {
    return 'Minimum score: $value';
  }
  @override
  String intelligencePolicyMinutes(String value) {
    return '$value min';
  }
  @override
  String intelligencePolicyHours(String value) {
    return '$value h';
  }
  @override
  String intelligenceChangeThreshold(String value) {
    return 'minimum score $value';
  }
  @override
  String intelligenceChangeSla(String value) {
    return 'deadline $value';
  }
  @override
  String intelligenceChangeNotify(String value) {
    return 'notify from $value';
  }
  @override
  String intelligenceChangeCategories(String value) {
    return 'categories: $value';
  }
  @override
  String intelligenceChangeAuto(String value) {
    return 'without review: $value';
  }
  @override
  String intelligenceOpsQuota(String value) {
    return 'today\'s quota $value';
  }
  @override
  String intelligenceOpsLastRun(String value) {
    return 'last fetch $value';
  }
  @override
  String intelligenceOpsDrift(String value) {
    return 'The response format changed: $value';
  }
  @override
  String intelligenceScenarioDone(String value) {
    return '$value demo signals in the curators\' queue.';
  }
  @override
  String get timeJustNow => 'just now';

  @override
  String timeAgoMinutes(String value) {
    return '$value min ago';
  }
  @override
  String timeAgoHours(String value) {
    return '$value h ago';
  }
  @override
  String timeToday(String value) {
    return 'today $value';
  }
  @override
  String timeTomorrow(String value) {
    return 'tomorrow $value';
  }
  @override
  String timeYesterday(String value) {
    return 'yesterday $value';
  }
  @override
  String intelligenceValidUntil(String value) {
    return 'valid until $value';
  }
  @override
  String intelligenceEndedAt(String value) {
    return 'ended $value';
  }
  @override
  String get intelligenceSeeAlert => 'See alert';

  @override
  String get intelligenceSeeOnMap => 'See on the map';

  @override
  String get intelligenceEndAlert => 'End alert';

  @override
  String get intelligenceEndConfirmTitle => 'End this alert?';

  @override
  String get intelligenceEndConfirmBody => 'The alert leaves the feed and the map and gets no more updates. The timeline is kept.';

  @override
  String get intelligenceEndConfirm => 'End';

  @override
  String get intelligenceEndNote => 'Ended by the curators.';

  @override
  String get intelligenceAlertEnded => 'Alert ended.';

  @override
  String get intelligenceScoreHow => 'How the score was computed';

  @override
  String intelligenceScoreBadge(String value) {
    return 'score $value';
  }
  @override
  String get intelligencePolicySummaryTitle => 'How it works here';

  @override
  String intelligencePolicySummaryCategories(String value) {
    return 'Coming in: $value.';
  }
  @override
  String intelligencePolicySummaryQueue(String value) {
    return 'Curators decide within $value.';
  }
  @override
  String intelligencePolicySummaryThreshold(String value) {
    return 'Signals scoring $value or more ask for a decision; lower ones are only recorded.';
  }

  @override
  String intelligencePolicySummaryNotify(String value) {
    return 'Notifies people from $value; below that, only in the feed and on the map.';
  }
  @override
  String intelligencePolicySummaryAuto(String value) {
    return 'Published without review (labelled): $value.';
  }
  @override
  String get intelligencePolicySummaryNoAuto => 'Nothing is published without the curators.';

  @override
  String get intelligencePolicyUnsaved => 'Unsaved changes';

  @override
  String get intelligencePolicyDiscard => 'Discard';

  @override
  String get intelligenceHealthHealthy => 'Healthy';

  @override
  String get intelligenceHealthDegraded => 'Unstable';

  @override
  String get intelligenceHealthUnhealthy => 'Down';

  @override
  String get intelligenceHealthUnknown => 'Unknown';

  @override
  String get wellnessActionError => 'That did not work. Try again.';

  @override
  String get wellnessActiveLabel => 'Visible to the territory';

  @override
  String get wellnessAddress => 'Address or landmark';

  @override
  String get wellnessAddressHint => 'Shown to people who book';

  @override
  String get wellnessAgenda => 'Schedule';

  @override
  String get wellnessAllCategories => 'All';

  @override
  String get wellnessAudienceAll => 'Residents and visitors';

  @override
  String get wellnessAudienceResidents => 'Residents only';

  @override
  String get wellnessAvailable => 'Available';

  @override
  String get wellnessAvailableTimes => 'Available times';

  @override
  String get wellnessBook => 'Book';

  @override
  String get wellnessBookConflict => 'That time is no longer available. Pick another one.';

  @override
  String get wellnessBookForbidden => 'This service is for residents only.';

  @override
  String get wellnessBookedMsg => 'Session booked! The confirmation is in your notifications.';

  @override
  String get wellnessCancel => 'Cancel';

  @override
  String get wellnessCancelAnytime => 'Until it starts';

  @override
  String get wellnessCancelBody => 'The spot becomes free for someone else.';

  @override
  String get wellnessCancelConfirm => 'Cancel';

  @override
  String get wellnessCancelNoRefund => 'The refund window has passed: if you cancel now, the amount is not returned.';

  @override
  String get wellnessCancelSlot => 'Cancel time';

  @override
  String get wellnessCancelSlotBody => 'All spots are cancelled, everyone who paid is refunded and notified.';

  @override
  String get wellnessCancelSlotTitle => 'Cancel this time?';

  @override
  String get wellnessCancelTitle => 'Cancel booking?';

  @override
  String get wellnessCancellation => 'Cancellation with refund';

  @override
  String get wellnessCancellationLabel => 'Refund until';

  @override
  String get wellnessCancelled => 'Booking cancelled.';

  @override
  String get wellnessCapacityLabel => 'Spots per time';

  @override
  String get wellnessCategories => 'Types of service';

  @override
  String get wellnessCategory => 'Category';

  @override
  String get wellnessChooseService => 'Choose the service';

  @override
  String get wellnessConfirmBooking => 'Confirm booking';

  @override
  String get wellnessConfirmTitle => 'Confirm';

  @override
  String get wellnessDescription => 'Description';

  @override
  String get wellnessDurationLabel => 'Duration';

  @override
  String get wellnessEditService => 'Edit service';

  @override
  String get wellnessEditSpace => 'Edit space';

  @override
  String get wellnessEmptyAgenda => 'Nothing booked yet';

  @override
  String get wellnessEmptyAgendaHint => 'Pick a space or professional and book a time.';

  @override
  String get wellnessEmptyProviders => 'No professionals here yet';

  @override
  String get wellnessEmptyProvidersHint => 'Residents who offer services can list them in the provider area.';

  @override
  String get wellnessEmptySpaces => 'No spaces registered yet';

  @override
  String get wellnessEmptySpacesHint => 'Studios, rooms and holistic houses in the territory show up here with their schedule.';

  @override
  String get wellnessFormatGroup => 'Group';

  @override
  String get wellnessFormatIndividual => 'Individual';

  @override
  String get wellnessFree => 'Free';

  @override
  String get wellnessFreeNotice => 'It is free: your spot is confirmed right away.';

  @override
  String get wellnessFrom => 'from';

  @override
  String get wellnessHoldExpired => 'The Pix window has ended. Book again.';

  @override
  String get wellnessHowToPay => 'How people pay';

  @override
  String get wellnessIPaid => 'I have paid';

  @override
  String get wellnessInvalidForm => 'Fill in the required fields.';

  @override
  String get wellnessJourneyTitle => 'Book wellness';

  @override
  String get wellnessKeep => 'Keep';

  @override
  String get wellnessLead => 'Spaces and professionals in the territory, with schedules and in-app payment.';

  @override
  String get wellnessMyNextSlots => 'My next times';

  @override
  String get wellnessMyServices => 'My services';

  @override
  String get wellnessMySpaces => 'My spaces';

  @override
  String get wellnessNeedsReceivingAccount => 'To charge through the app, set up where you receive.';

  @override
  String get wellnessNewService => 'Offer a service';

  @override
  String get wellnessNewSpace => 'Register a space';

  @override
  String get wellnessNextSlots => 'Next times';

  @override
  String get wellnessNoMyServices => 'You do not offer services yet.';

  @override
  String get wellnessNoMySlots => 'No open times.';

  @override
  String get wellnessNoOpenSlots => 'No times with open spots right now.';

  @override
  String get wellnessNoSlots => 'No open times';

  @override
  String get wellnessNoSlotsProviderHint => 'Open a time so people can book.';

  @override
  String get wellnessNoSlotsSpace => 'Free schedule for the next 30 days';

  @override
  String get wellnessNoSlotsSpaceHint => 'Times for services held here show up on this schedule.';

  @override
  String get wellnessNobodyYet => 'Nobody has booked yet.';

  @override
  String get wellnessOfferHere => 'Offer a service here';

  @override
  String get wellnessOneSpot => '1 spot';

  @override
  String get wellnessOnlyResidents => 'Only verified residents register spaces and offer services.';

  @override
  String get wellnessOpenSlot => 'Open a time';

  @override
  String get wellnessOpenToProvidersHint => 'Other professionals can hold services here; their times join the space schedule.';

  @override
  String get wellnessOpenToProvidersLabel => 'Open to other professionals';

  @override
  String get wellnessPastBookings => 'Past';

  @override
  String get wellnessPaused => 'Paused';

  @override
  String get wellnessPayNow => 'Pay';

  @override
  String get wellnessPayTitle => 'Payment';

  @override
  String get wellnessPaymentDirect => 'On site';

  @override
  String get wellnessPaymentFree => 'Free';

  @override
  String get wellnessPaymentInApp => 'Pix in the app';

  @override
  String get wellnessPixPending => 'The payment has not arrived yet. Wait a moment and try again.';

  @override
  String get wellnessPlace => 'Place';

  @override
  String get wellnessPlaceToArrange => 'To arrange with the professional';

  @override
  String get wellnessPriceLabel => 'Price per person';

  @override
  String get wellnessProfessional => 'Professional';

  @override
  String get wellnessProviderArea => 'For providers';

  @override
  String get wellnessProviderLead => 'Your services, times and what you have to receive.';

  @override
  String get wellnessReceivables => 'Earnings';

  @override
  String get wellnessRefundPolicyHint => 'Cancel within the service window and the amount is refunded. If the professional cancels, it is always refunded.';

  @override
  String get wellnessReleased => 'Released';

  @override
  String get wellnessResidentsOnlyShort => 'residents only';

  @override
  String get wellnessSave => 'Save';

  @override
  String get wellnessSaved => 'Saved.';

  @override
  String get wellnessScheduled => 'Pending release';

  @override
  String get wellnessSeeAgenda => 'See schedule';

  @override
  String get wellnessSelectedSpace => 'Chosen space';

  @override
  String get wellnessService => 'Service';

  @override
  String get wellnessServiceTitle => 'Service name';

  @override
  String get wellnessServiceTitleHint => 'E.g. Sunrise yoga';

  @override
  String get wellnessSessionCancelled => 'cancelled';

  @override
  String get wellnessSetUp => 'Set up';

  @override
  String get wellnessSlotActions => 'Time actions';

  @override
  String get wellnessSlotCancelled => 'Time cancelled. Everyone who booked was notified.';

  @override
  String get wellnessSlotOpened => 'Time opened.';

  @override
  String get wellnessSlotOverlap => 'You already have a time that overlaps this one.';

  @override
  String get wellnessSoldOut => 'Sold out';

  @override
  String get wellnessSpaceName => 'Space name';

  @override
  String get wellnessSpaceOpenToProviders => 'Shared schedule';

  @override
  String get wellnessSpaceOwnAgenda => 'Space schedule';

  @override
  String get wellnessStatusAwaitingPayment => 'Awaiting Pix';

  @override
  String get wellnessStatusCancelled => 'Cancelled';

  @override
  String get wellnessStatusConfirmed => 'Confirmed';

  @override
  String get wellnessStatusRefunded => 'Refunded';

  @override
  String get wellnessTabAgenda => 'My bookings';

  @override
  String get wellnessTabProviders => 'Professionals';

  @override
  String get wellnessTabSpaces => 'Spaces';

  @override
  String get wellnessTime => 'Time';

  @override
  String get wellnessValue => 'Price';

  @override
  String get wellnessWhoBooked => 'Who booked';

  @override
  String get wellnessWhoCanBook => 'Who can book';

  @override
  String wellnessCancelUntil(String hours) {
    return 'Up to ${hours} h before';
  }

  @override
  String wellnessCancelWithRefund(String amount) {
    return 'You get ${amount} back.';
  }

  @override
  String wellnessDirectNotice(String name) {
    return 'You pay ${name} directly, on site. Your spot is confirmed right away.';
  }

  @override
  String wellnessFeeInfo(String percent, String net) {
    return 'Platform fee of ${percent}%: you receive ${net} per person after the session.';
  }

  @override
  String wellnessFeeShort(String amount) {
    return 'fee ${amount}';
  }

  @override
  String wellnessHoldUntil(String time) {
    return 'Your spot is held until ${time}. After that, it becomes free again.';
  }

  @override
  String wellnessHoursBefore(String hours) {
    return '${hours} h before';
  }

  @override
  String wellnessInAppNotice(String minutes) {
    return 'Pix payment in the app. Your spot is held for ${minutes} minutes while the payment arrives.';
  }

  @override
  String wellnessPayOnSite(String price) {
    return '${price} on site';
  }

  @override
  String wellnessPayWithPix(String price) {
    return 'Pay ${price} with Pix';
  }

  @override
  String wellnessPriceTooHigh(String max) {
    return 'The maximum price is ${max}.';
  }

  @override
  String wellnessReceivablesHint(String fees) {
    return 'Amounts after the platform fee (${fees} in total). Your share goes straight to your receiving account through the payment provider; it stays "pending release" until the session happens.';
  }

  @override
  String wellnessRefundInfo(String amount) {
    return 'Refund of ${amount}';
  }

  @override
  String wellnessReleaseOn(String when) {
    return 'Released on ${when}';
  }

  @override
  String wellnessSpaceBy(String name) {
    return 'Run by ${name}';
  }

  @override
  String wellnessSpots(String count) {
    return '${count} spots';
  }

  @override
  String get wellnessRefundWindowPassed => 'The refund window ended while you were deciding. Nothing was cancelled; check again.';

  @override
  String wellnessCancelledRefund(String amount) {
    return 'Booking cancelled. ${amount} is coming back to you.';
  }

  @override
  String get wellnessReviews => 'Reviews';

  @override
  String get wellnessSpaceRequests => 'Requests to work here';

  @override
  String get wellnessAccept => 'Accept';

  @override
  String get wellnessReject => 'Decline';

  @override
  String get wellnessRequestApproved => 'Service accepted. The professional was notified.';

  @override
  String get wellnessRequestRejected => 'Request declined. The professional was notified.';

  @override
  String get wellnessPhotos => 'Photos and video';

  @override
  String get wellnessSavedAwaitingSpace => 'Saved. The space needs to accept before you open times there.';

  @override
  String get wellnessSpaceApprovalHint => 'The space keeper gets a request and must accept before you open times there.';

  @override
  String get wellnessRepeatWeekly => 'Repeat weekly';

  @override
  String get wellnessOnlyOnce => 'Just once';

  @override
  String get wellnessReview => 'Review';

  @override
  String get wellnessReviewTitle => 'How was it?';

  @override
  String get wellnessReviewComment => 'Comment (optional)';

  @override
  String get wellnessReviewThanks => 'Thanks for the review!';

  @override
  String get wellnessSend => 'Send';

  @override
  String wellnessAwaitingSpace(String space) {
    return 'Waiting for ${space} to accept the service. You can open times there after that.';
  }

  @override
  String wellnessRejectedBySpace(String space) {
    return '${space} will not host this service. Choose another place to open times.';
  }

  @override
  String wellnessSlotsOpened(String count) {
    return '${count} times opened.';
  }

  @override
  String wellnessSlotsOpenedSkipped(String count, String skipped) {
    return '${count} times opened; ${skipped} weeks left out (overlap or beyond the limit).';
  }

  @override
  String wellnessWeeksCount(String count) {
    return '${count} weeks';
  }

  @override
  String wellnessStars(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$count stars',
      one: '1 star',
    );
    return '$_temp0';
  }

  @override
  String get productStockLabel => 'Stock (optional)';

  @override
  String get productStockHint => 'Leave blank if you do not track quantity.';

  @override
  String get productSoldOut => 'Sold out';

  @override
  String productStockLeft(String count) {
    return '${count} left';
  }

  @override
  String get forgotPassword => 'Forgot my password';

  @override
  String get forgotPasswordSent => 'If there is a password account with this email, we sent a link to create a new password.';

  @override
  String get resetPasswordTitle => 'New password';

  @override
  String get resetPasswordSubtitle => 'Open the email link on this device or paste its code here.';

  @override
  String get resetPasswordCode => 'Code from the email';

  @override
  String get resetPasswordCodeHint => 'Paste the code from the link';

  @override
  String get resetPasswordNew => 'New password';

  @override
  String get resetPasswordSave => 'Save new password';

  @override
  String get resetPasswordDone => 'Password changed. Sign in with the new password.';

  @override
  String get resetPasswordInvalid => 'This link expired or was already used. Request a new one.';

  @override
  String get resetPasswordResend => 'Send another link';

  @override
  String get emailConfirmTitle => 'Confirm email';

  @override
  String get emailConfirmWorking => 'Confirming your email…';

  @override
  String get emailConfirmDone => 'Email confirmed. You can now post, sell and request residency.';

  @override
  String get emailConfirmInvalid => 'This confirmation link is invalid or has expired. Sign in and ask for a new one.';

  @override
  String get emailConfirmContinue => 'Continue';

  @override
  String get emailConfirmBanner => 'Confirm your email to post, sell and request residency. We sent you a link.';

  @override
  String get emailConfirmResend => 'Resend link';

  @override
  String get emailConfirmResent => 'Link sent again. Check your inbox.';

  @override
  String get logoutAllDevices => 'Sign out of all devices';

  @override
  String get logoutAllDevicesBody => 'Every open session of this account, including this one, will be ended.';

  @override
  String get territoryFinance => 'Territory finances';

  @override
  String territoryFinanceLead(String days) {
    return 'Paid sales, fee and split in the territory over the last ${days} days.';
  }

  @override
  String get territoryFinanceSales => 'Paid sales';

  @override
  String get territoryFinanceGross => 'Sold';

  @override
  String get territoryFinanceFee => 'Fee';

  @override
  String get territoryFinanceSplit => 'Fee split';

  @override
  String get territoryFinanceImplementer => 'Implementer';

  @override
  String get territoryFinanceFund => 'Territory fund';

  @override
  String get territoryFinancePlatform => 'Platform';

  @override
  String get territoryFinanceNet => 'Platform balance in the territory';

  @override
  String get territoryFinanceNoSales => 'No paid sales in this period.';

  @override
  String get territoryFinanceTeam => 'Finance team';

  @override
  String territoryFinanceTeamLead(String max) {
    return 'Residents appointed by the curators to look after the territory finances. Up to ${max} people.';
  }
  @override
  String get territoryFinanceTeamLeadNoMax => 'Residents appointed by the curators to look after the territory\'s finances.';

  @override
  String get territoryFinanceTeamEmpty => 'No one on the finance team yet.';

  @override
  String territoryFinanceSince(String date) {
    return 'Since ${date}';
  }

  @override
  String get territoryFinanceAppoint => 'Appoint a resident';

  @override
  String get territoryFinanceAppointSearch => 'Search residents by name';

  @override
  String get territoryFinanceAppointNone => 'No residents found.';

  @override
  String territoryFinanceAppointed(String name) {
    return '${name} is now on the finance team.';
  }

  @override
  String get territoryFinanceRemove => 'Remove from the team';

  @override
  String get territoryFinanceLeave => 'Leave the team';

  @override
  String get territoryFinanceRemoved => 'Finance team updated.';

  @override
  String get territoryFinanceFull => 'The team is full.';

  @override
  String get territoryFinanceOnlyCurators => 'Only curators see the team; the numbers stay with the people they appoint.';

  @override
  String get territoryFinanceYou => 'You';

  @override
  String get dataSourcesTitle => 'Data sources';

  @override
  String get dataSourcesManageHint => 'Map and alerts from open data';

  @override
  String get dataSourcesLead => 'The territory starts with what open data already knows. Places arrive on the map as suggestions for residents to confirm. Every source starts on; turn off what doesn\'t fit here.';

  @override
  String get dataSourcesEmptyTitle => 'No data sources for this territory';

  @override
  String get dataSourcesEmptyHint => 'When there is open data about this area (places, alerts, references), it shows up here for the curators to turn on or off.';

  @override
  String get dataSourcesKindAlerts => 'Alerts';

  @override
  String get dataSourcesKindPlaces => 'Places';

  @override
  String get dataSourcesKindReference => 'Official data';

  @override
  String get dataSourcesKindKnowledge => 'Knowledge';

  @override
  String get dataSourcesComingSoon => 'Coming soon';

  @override
  String get dataSourcesNeverRun => 'Not updated yet';

  @override
  String dataSourcesLastRun(String date, String count) {
    return 'Updated ${date} · ${count} new';
  }

  @override
  String get dataSourcesLastError => 'The last update failed; we\'ll try again soon.';

  @override
  String dataSourcesEvery(String interval) {
    return 'Every ${interval}';
  }

  @override
  String get dataSourcesFrequency => 'Update frequency';

  @override
  String dataSourcesDefault(String interval) {
    return 'Default (${interval})';
  }

  @override
  String get dataSourcesRunNow => 'Update now';

  @override
  String dataSourcesRunDone(String count) {
    return 'Done: ${count} new items in the territory.';
  }

  @override
  String dataSourcesLicense(String license) {
    return 'License: ${license}';
  }

  @override
  String get dataSourcesAdminOnly => 'Official risk alert: only the platform administration can turn it off.';

  @override
  String get dataSourcesComingSoonDetail => 'No connector yet. Your choice is saved and applies when the source arrives.';

  @override
  String get dataSourcesLoadError => 'Couldn\'t load the data sources.';

  @override
  String get dataSourcesSaveError => 'Couldn\'t save. Try again.';

  @override
  String dataSourcesMinutes(String count) {
    return '${count} min';
  }

  @override
  String dataSourcesHours(String count) {
    return '${count} h';
  }

  @override
  String get dataSourcesOneDay => '1 day';

  @override
  String dataSourcesDays(String count) {
    return '${count} days';
  }

  @override
  String get mapPlaceCopied => 'Copied';

  @override
  String get mapPlaceDataCredit => 'Data: © OpenStreetMap contributors';

  @override
  String mapPlaceKind(String kind) {
    String _temp0 = intl.Intl.selectLogic(
      kind,
      {
        'waterfall': 'Waterfall',
        'beach': 'Beach',
        'peak': 'Peak / hill',
        'viewpoint': 'Viewpoint',
        'nature': 'Natural area',
        'park': 'Park / square',
        'camping': 'Camping',
        'lodging': 'Lodging',
        'food': 'Food and drink',
        'shop': 'Shop',
        'health': 'Health',
        'school': 'School',
        'worship': 'Place of worship',
        'government': 'Public office',
        'bank': 'Bank',
        'fuel': 'Gas station',
        'attraction': 'Tourist attraction',
        'sport': 'Sports and leisure',
        'service': 'Service',
        'other': 'Place on the map',
      },
    );
    return '$_temp0';
  }

  @override
  String get mapPlaceToConfirm => 'to be confirmed';

  @override
  String get mapFilterNature => 'Nature';

  @override
  String get mapFilterFood => 'Food';

  @override
  String get mapFilterLodging => 'Lodging';

  @override
  String get mapFilterShopping => 'Shopping';

  @override
  String get mapFilterHealth => 'Health';

  @override
  String get mapFilterServices => 'Services';

  @override
  String get mapFilterTours => 'Things to do';

  @override
  String get mapFilterAlerts => 'Alerts';

  @override
  String get mapFilterEvents => 'Events';

  @override
  String get navCreate => 'Create';

  @override
  String get navTerritory => 'Territory';

  @override
  String get myTerritoryTitle => 'My Territory';

  @override
  String get myTerritoryIntroPrefix => 'What is happening in ';

  @override
  String get myTerritoryIntroSuffix => ' and how you can help.';

  @override
  String get myTerritoryIntro => 'What is happening in the territory and how you can help.';

  @override
  String get intentCooperate => 'Cooperate';

  @override
  String get intentTrade => 'Trade and buy';

  @override
  String get intentCare => 'Care';

  @override
  String get intentParticipate => 'Participate';

  @override
  String get needsYouTitle => 'Needs you';

  @override
  String get needsYouEmptyTitle => 'Nothing needs help right now';

  @override
  String get needsYouEmptyText => 'Ask or offer something: neighbours reply.';

  @override
  String get needsYouAskOrOffer => 'Ask or offer';

  @override
  String get needsYouEventMeta => 'Event · confirm attendance';

  @override
  String get needsYouVotingMeta => 'Open voting · your vote counts';

  @override
  String get allFeaturesTitle => 'All features';

  @override
  String get allFeaturesHint => 'The full directory, to go straight to what you need.';

  @override
  String get createSheetTitle => 'What do you want to do?';

  @override
  String get createShareTitle => 'Share a moment';

  @override
  String get createShareHint => 'Photo or text';

  @override
  String get createOfferTitle => 'Offer something';

  @override
  String get createOfferHint => 'Give, lend or offer what you do';

  @override
  String get createAskTitle => 'Ask for something';

  @override
  String get createAskHint => 'Neighbours reply';

  @override
  String get createGroupOrganize => 'Organize';

  @override
  String get createGroupTrade => 'Trade and sell';

  @override
  String get createIntentEvent => 'Event';

  @override
  String get createProposal => 'Community proposal';

  @override
  String get createTrade => 'Trade';

  @override
  String get createSell => 'Sell at the market';

  @override
  String get feedCtxEvent => 'Event';

  @override
  String get feedCtxVoting => 'Vote';

  @override
  String get feedCtxGroupBuy => 'Group buy';

  @override
  String get feedCtxNeed => 'Request';

  @override
  String get feedCtxOffer => 'Offer';

  @override
  String get feedCtxTrade => 'Trade';

  @override
  String get feedCtxActParticipate => 'Join';

  @override
  String get feedCtxActVote => 'Vote';

  @override
  String get feedCtxActJoinBuy => 'Join the buy';

  @override
  String get feedCtxActHelp => 'I can help';

  @override
  String get feedCtxActInterest => 'I am interested';

  @override
  String get feedCtxActTrade => 'Propose a trade';

  @override
  String get createProject => 'Project';

  @override
  String needsYouProjectMeta(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      one: 'Project · 1 open need',
      other: 'Project · ${count} open needs',
    );
    return '$_temp0';
  }

  @override
  String get projectsTitle => 'Projects';

  @override
  String get projectsLead => 'Neighbours\' projects to care for the territory. Join, follow or offer what you have.';

  @override
  String get projectsTabNear => 'Nearby';

  @override
  String get projectsTabMine => 'Mine';

  @override
  String get projectsEmptyNear => 'No projects here yet.';

  @override
  String get projectsEmptyNearHint => 'A garden, a work party, a course: start with three people.';

  @override
  String get projectsEmptyMine => 'You are not in any project yet.';

  @override
  String get projectPropose => 'Propose a project';

  @override
  String get projectProposeFirst => 'Propose the first one';

  @override
  String get projectOnlyResidentsPropose => 'Only residents propose and join. Everyone can follow and offer help.';

  @override
  String get projectOnlyResidents => 'Only residents can do this.';

  @override
  String get projectConflict => 'This has changed. Refresh and try again.';

  @override
  String get projectNotFound => 'Project not found.';

  @override
  String get projectActionError => 'That didn\'t work. Try again.';

  @override
  String get projectTitle => 'Project';

  @override
  String get projectProposeTitle => 'Propose a project';

  @override
  String get projectProposeLead => 'Say what you want to do and why. Needs are added later, in the project.';

  @override
  String get projectTitleLabel => 'Project name';

  @override
  String get projectGoalLabel => 'Goal';

  @override
  String get projectAreaLabel => 'Area';

  @override
  String get projectStepsLabel => 'Steps';

  @override
  String get projectStepsHint => 'One per line. The first is the current one.';

  @override
  String get projectFormingNotice => 'The project starts as forming and begins when three residents join.';

  @override
  String get projectCreated => 'Project proposed.';

  @override
  String get projectAreaRegeneration => 'Regeneration';

  @override
  String get projectAreaFood => 'Food';

  @override
  String get projectAreaCare => 'Care';

  @override
  String get projectAreaCulture => 'Culture';

  @override
  String get projectAreaKnowledge => 'Knowledge';

  @override
  String get projectAreaInfrastructure => 'Infrastructure';

  @override
  String get projectAreaOther => 'Other';

  @override
  String get projectStatusForming => 'Forming';

  @override
  String get projectStatusActive => 'Active';

  @override
  String get projectStatusCompleted => 'Completed';

  @override
  String get projectStatusClosed => 'Closed';

  @override
  String get projectNeedMaterial => 'Material';

  @override
  String get projectNeedTool => 'Tool';

  @override
  String get projectNeedPeople => 'People';

  @override
  String get projectNeedTransport => 'Transport';

  @override
  String get projectNeedKnowledge => 'Knowledge';

  @override
  String get projectNeedOther => 'Other';

  @override
  String get projectCommitmentOffered => 'Offered';

  @override
  String get projectCommitmentConfirmed => 'Confirmed';

  @override
  String get projectCommitmentFulfilled => 'Fulfilled';

  @override
  String get projectCommitmentWithdrawn => 'Withdrawn';

  @override
  String projectPeopleCount(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      one: '1 person',
      other: '${count} people',
    );
    return '$_temp0';
  }

  @override
  String projectOpenNeeds(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      one: '1 open need',
      other: '${count} open needs',
    );
    return '$_temp0';
  }

  @override
  String projectMissingPeople(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      one: '1 more person needed to start.',
      other: '${count} more people needed to start.',
    );
    return '$_temp0';
  }

  @override
  String projectProgress(int percent) {
    return '${percent}% of the steps';
  }

  @override
  String projectStepsDone(int done, int total) {
    return '${done} of ${total} steps done';
  }

  @override
  String projectNowStep(String step) {
    return 'Now: ${step}';
  }

  @override
  String projectProposedBy(String name) {
    return 'Proposed by ${name}';
  }

  @override
  String projectOrganizerName(String name) {
    return '${name} · organizer';
  }

  @override
  String get projectYouParticipate => 'You\'re in';

  @override
  String get projectJoin => 'Join';

  @override
  String get projectJoined => 'You joined the project.';

  @override
  String get projectLeave => 'Leave project';

  @override
  String get projectLastOrganizer => 'The only organizer can\'t leave: hand it over first.';

  @override
  String get projectFollow => 'Follow';

  @override
  String get projectFollowing => 'Following';

  @override
  String get projectStepsTitle => 'Steps';

  @override
  String get projectStepDone => 'Done';

  @override
  String get projectStepNow => 'Now';

  @override
  String get projectStepPlanned => 'Later';

  @override
  String get projectNeedsTitle => 'What\'s needed';

  @override
  String get projectNeedsEmpty => 'No open needs right now.';

  @override
  String get projectNeedsEmptyOrganizer => 'Say what the project needs: material, tools, people, transport, know-how.';

  @override
  String projectNeedProgress(String count, String goal, String unit) {
    return '${count} of ${goal} ${unit}';
  }

  @override
  String get projectNeedCovered => 'Covered. Thank you!';

  @override
  String projectNeedMissing(String count, String unit) {
    return '${count} ${unit} still needed';
  }

  @override
  String projectYouOffered(String quantity, String unit, String status) {
    return 'You offered ${quantity} ${unit} · ${status}';
  }

  @override
  String get projectWithdraw => 'Withdraw';

  @override
  String get projectWithdrawn => 'You withdrew your offer.';

  @override
  String get projectOfferHelp => 'Offer help';

  @override
  String get projectOfferHelpTitle => 'Offer help';

  @override
  String get projectQuantityLabel => 'Quantity';

  @override
  String get projectQuantityInvalid => 'Enter a quantity above zero.';

  @override
  String get projectNoteLabel => 'Note (optional)';

  @override
  String get projectNoteHint => 'When and how you deliver';

  @override
  String get projectOfferPrivacy => 'Only you and the organizers see your offer.';

  @override
  String get projectHelpOffered => 'Help offered. The organizers will confirm.';

  @override
  String get projectAlreadyOffered => 'You already offered help for this need.';

  @override
  String get projectAddNeed => 'Add a need';

  @override
  String get projectNeedTitleLabel => 'What the project needs';

  @override
  String get projectUnitLabel => 'Unit';

  @override
  String get projectUnitHint => 'seedlings, hours, people';

  @override
  String get projectHelpOfferedTitle => 'Help offered';

  @override
  String projectCommitmentLine(String name, String quantity, String unit, String need) {
    return '${name}: ${quantity} ${unit} · ${need}';
  }

  @override
  String get projectConfirm => 'Confirm';

  @override
  String get projectMarkFulfilled => 'Fulfilled';

  @override
  String get projectThanked => 'Marked as fulfilled.';

  @override
  String get projectPeopleTitle => 'Who\'s in';

  @override
  String get projectHistoryTitle => 'History';

  @override
  String get projectPhotosLabel => 'Photos: the place, the before and the progress';

  @override
  String get projectAddPhotos => 'Add photos';

  @override
  String get feedCtxProject => 'Project';

  @override
  String get feedCtxActProject => 'See what\'s needed';

  @override
  String get eventPhotosLabel => 'Event photos: up to 6, the first is the cover';

  @override
  String eventPhotosTooMany(int count) {
    return 'Up to ${count} photos per event. Remove some to continue.';
  }

  @override
  String get mediaPhotosTitle => 'Photos';

  @override
  String mediaPhotosLimit(int count) {
    return 'The first photo becomes the cover. Up to ${count}.';
  }

  @override
  String get mapFilterProjects => 'Projects';

  @override
  String get mapProject => 'Territory project';

  @override
  String get projectPlaceLabel => 'Where it happens (optional)';

  @override
  String get projectPlaceChoose => 'Choose the place';

  @override
  String get projectPlaceHint => 'With a place, the project shows on the map';

  @override
  String get projectPlaceOnMap => 'Shows on the map';

  @override
  String get projectPlaceUnnamed => 'Place on the map';

  @override
  String get projectPlaceRemove => 'Remove place';

  @override
  String get projectPlaceTitle => 'Where the project happens';

  @override
  String get projectPlaceLead => 'Pick one of the places on the territory map.';

  @override
  String get projectPlaceSaved => 'Place saved. The project shows on the map.';
  String get chatAttachPhoto => 'Attach photo';

  @override
  String get chatPickPhoto => 'Choose from gallery';

  @override
  String get chatPhoto => 'Photo';

  @override
  String get chatPhotoReady => 'Photo ready. Add a message if you like, then send.';

  @override
  String get chatPhotoRemove => 'Remove photo';

  @override
  String feedCtxByOrganizes(String name) {
    return '${name} is organizing';
  }

  @override
  String feedCtxByAsks(String name) {
    return '${name} is asking';
  }

  @override
  String feedCtxByOffers(String name) {
    return '${name} is offering';
  }

  @override
  String feedCtxByTrades(String name) {
    return '${name} proposes a swap';
  }

  @override
  String feedCtxByProposes(String name) {
    return 'Proposed by ${name}';
  }

  @override
  String get eventLinkMissing => 'This event is no longer on the calendar.';

  @override
  String get eventTradeFair => 'Swap fair';

  @override
  String get eventTradeFairSwitch => 'This is a swap fair';

  @override
  String get eventTradeFairHint => 'Everyone can say what they will bring.';

  @override
  String get eventBringingTitle => 'What you will bring';

  @override
  String get eventBringingEmpty => 'Tell your neighbors what you will bring to swap.';

  @override
  String get eventBringingAdd => 'Tell';

  @override
  String get eventBringingChange => 'Change';

  @override
  String get eventBringingHint => 'E.g. seedlings, books, kids’ clothes';

  @override
  String eventBringingPerson(String what) {
    return 'brings: ${what}';
  }

  @override
  String get tradeFairsTitle => 'Upcoming swap fairs';

  @override
  String get tradeFairsNew => 'Schedule a swap fair';

  @override
  String get eventsSeeAgenda => 'See the calendar';

  @override
  String get votingsSeeAll => 'See all votes';

  @override
  String get searchTitle => 'Search';

  @override
  String get searchHint => 'Projects, events, requests, products, features…';

  @override
  String get searchClear => 'Clear search';

  @override
  String get searchTypeMore => 'Type one more letter to search the territory.';

  @override
  String get searchInTerritory => 'In the territory';

  @override
  String get searchFunctions => 'Features';

  @override
  String get searchAllFunctions => 'All features';

  @override
  String get searchNoFunctions => 'No feature with that name.';

  @override
  String searchNothingFound(String query) {
    return 'Nothing in the territory matching “${query}”.';
  }

  @override
  String get searchProduct => 'Product';

  @override
  String get searchOpen => 'Search';

  @override
  String get searchKwProjects => 'project volunteer help garden';

  @override
  String get searchKwEvents => 'event calendar meeting party workshop';

  @override
  String get searchKwDemands => 'request offer help service lend need';

  @override
  String get searchKwTrades => 'swap trade barter';

  @override
  String get searchKwMarket => 'market store product buy sell';

  @override
  String get searchKwGroupBuy => 'group buy together';

  @override
  String get searchKwDeliveries => 'delivery ride lift transport';

  @override
  String get searchKwHosting => 'stay room house lodging';

  @override
  String get searchKwGovernance => 'vote proposal governance council';

  @override
  String get searchKwMap => 'map place where trail';

  @override
  String get searchKwAssets => 'river spring water resource nature';

  @override
  String get searchKwAlerts => 'alert warning risk rain';

  @override
  String get searchKwWellness => 'wellness yoga therapy meditation';

  @override
  String get searchKwWallet => 'wallet money pay balance';

  @override
  String get searchKwChat => 'chat message channel group';

  @override
  String projectNeedsSummary(int covered, int total) {
    return '${covered} of ${total} covered';
  }

  @override
  String projectCollaborators(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      one: '1 person is helping',
      other: '${count} people are helping',
    );
    return '$_temp0';
  }

  @override
  String get myTerritorySearchTitle => 'Search the territory';

  @override
  String get myTerritorySearchHint => 'Features, projects, requests, products';

  @override
  String get myTerritoryThisWeek => 'This week';

  @override
  String get myTerritoryAgenda => 'Calendar';

  @override
  String get myTerritoryOpportunities => 'Opportunities';

  @override
  String get myTerritorySeeAll => 'See all';

  @override
  String get myTerritoryMadeNearby => 'Made nearby';

  @override
  String get myTerritoryToKnow => 'Good to know';

  @override
  String get myTerritoryProjectNeedsYou => 'Project · needs you';

  @override
  String myTerritoryProposedWith(String name, int count) {
    return 'Proposed by ${name} · ${count} taking part';
  }

  @override
  String get cycleDemoAlready => 'The Rio do Peixe demo was already here.';

  @override
  String get cycleDemoCreate => 'Create the Rio do Peixe demo';

  @override
  String get cycleDemoDone => 'Demo created: alerts, requests, work party and projects for Rio do Peixe.';

  @override
  String get insightActionAnswer => 'See the request';

  @override
  String get insightActionConnect => 'See the project';

  @override
  String get insightActionContribute => 'Contribute to the project';

  @override
  String get insightActionCreateProject => 'Start a project';

  @override
  String get insightActionDecide => 'Decide the project';

  @override
  String get insightActionGroupBuy => 'Organize a group buy';

  @override
  String get insightActionOpen => 'Open';

  @override
  String get insightActionVote => 'Take part in the decision';

  @override
  String insightAlerts(String count) {
    return '${count} confirmed alerts in the territory';
  }

  @override
  String get insightAlertsWhy => 'Confirmed alerts call for care. A project organizes who does what.';

  @override
  String get insightConfidenceHigh => 'High confidence: direct count of the data.';

  @override
  String get insightConfidenceMedium => 'Medium confidence: depends on an approximate comparison.';

  @override
  String get insightDismiss => 'Don\'t show';

  @override
  String get insightDismissed => 'This suggestion won\'t show for you anymore.';

  @override
  String get insightEvidence => 'Based on';

  @override
  String get insightLimitAlerts => 'Limitation: alerts are not grouped by place yet.';

  @override
  String get insightLimitText => 'Limitation: compares title words; it may group different things with the same name.';

  @override
  String insightNeedMeetsOffer(String keyword) {
    return 'A request and an offer match: "${keyword}"';
  }

  @override
  String get insightNeedMeetsOfferWhy => 'Someone in the territory offers something close to what another person asked for.';

  @override
  String insightOpenDecision(String count) {
    return '${count} open votes';
  }

  @override
  String get insightOpenDecisionWhy => 'The community is deciding. Your voice counts.';

  @override
  String insightPendingApproval(String count) {
    return '${count} projects awaiting the curators';
  }

  @override
  String get insightPendingApprovalWhy => 'A community project asking for the fund awaits the curators.';

  @override
  String insightProjectNeedMeetsOffer(String need, String offer) {
    return '"${need}" could come from: ${offer}';
  }

  @override
  String insightProjectNeedMeetsOfferWhy(String project) {
    return 'The project ${project} needs this and someone in the territory offers it. The project lead can link the offer and arrange it.';
  }

  @override
  String insightProjectNeedsHelp(String project, String needs) {
    return '${project} needs: ${needs}';
  }

  @override
  String get insightProjectNeedsHelpWhy => 'The project listed what is missing. Whoever has it can help.';

  @override
  String get insightRuleAlerts => 'Alerts calling for care';

  @override
  String get insightRuleNeedMeetsOffer => 'Request matching an offer';

  @override
  String get insightRuleOpenDecision => 'Open vote';

  @override
  String get insightRulePendingApproval => 'Project awaiting the curators';

  @override
  String get insightRuleProjectNeedMeetsOffer => 'Project need matching an offer';

  @override
  String get insightRuleProjectNeedsHelp => 'Project needing help';

  @override
  String get insightRuleSimilarNeeds => 'Similar requests';

  @override
  String get insightRulesLead => 'The curators choose which suggestions appear in the territory. Switched off, a rule disappears for everyone.';

  @override
  String get insightRulesTitle => 'Suggestion rules';

  @override
  String insightSimilarNeeds(String count, String keyword) {
    return '${count} similar requests: "${keyword}"';
  }

  @override
  String get insightSimilarNeedsWhy => 'Several people need the same thing: together they buy better or solve it with a project.';

  @override
  String get insightsActiveAlerts => 'Confirmed alerts';

  @override
  String get insightsActiveProjects => 'Ongoing projects';

  @override
  String get insightsActiveStores => 'Market stores';

  @override
  String get insightsCareProjects => 'Regeneration and care projects';

  @override
  String get insightsCompletedProjects => 'Completed projects';

  @override
  String get insightsDimCommunity => 'Community';

  @override
  String get insightsDimEconomy => 'Local economy';

  @override
  String get insightsDimGovernance => 'Decisions';

  @override
  String get insightsDimNature => 'Nature and regeneration';

  @override
  String get insightsLead => 'What Ará knows about the territory right now, from requests, offers, projects, events, nature and decisions — and what you can do with it.';

  @override
  String get insightsMethod => 'How it works: simple public rules over the territory\'s data, no score or ranking. A "—" means the source is unavailable; a "+" means at least that many. No suggestion acts on its own.';

  @override
  String get insightsNaturalAssets => 'Natural resources on the map';

  @override
  String get insightsNone => 'No suggestions for now.';

  @override
  String get insightsNoneHint => 'When requests repeat, projects need help or decisions are open, it shows up here.';

  @override
  String get insightsOpenGroupBuys => 'Open group buys';

  @override
  String get insightsOpenNeeds => 'Open requests';

  @override
  String get insightsOpenOffers => 'Neighbor offers';

  @override
  String get insightsOpenProjectNeeds => 'Open project needs';

  @override
  String get insightsOpenTrades => 'Open trades';

  @override
  String get insightsOpenVotings => 'Open votes';

  @override
  String get insightsProposedProjects => 'Projects being formed';

  @override
  String get insightsSuggestions => 'What you can do';

  @override
  String get insightsTitle => 'Territory view';

  @override
  String get insightsUnavailable => '—';

  @override
  String get insightsUpcomingEvents => 'Events in the next 30 days';

  @override
  String insightsUpdated(String when) {
    return 'Updated ${when}';
  }

  @override
  String get myTerritoryInsightsHint => 'Territory numbers and suggestions';

  @override
  String get searchKwInsights => 'overview insights numbers indicators suggestions';

  @override
  String get insightOpenDecisionOne => '1 open vote';

  @override
  String get offerConditionsHint => 'E.g. return within 3 days, pick up on site';

  @override
  String get offerConditionsLabel => 'Conditions (optional)';

  @override
  String offerConditionsLine(String conditions) {
    return 'Conditions: ${conditions}';
  }

  @override
  String get offerModeCommons => 'Commons';

  @override
  String get offerModeCommonsHelp => 'Commons belong to the territory: no owner and no price (a trail, a spring, a community library).';

  @override
  String get offerModeDonate => 'Give away';

  @override
  String get offerModeLend => 'Lend';

  @override
  String get offerModeQuestion => 'How is it available?';

  @override
  String get offerModeSell => 'Sell';

  @override
  String get offerModeShare => 'Share';

  @override
  String get weeklySlotAdd => 'Add a time';

  @override
  String get weeklySlotAddConfirm => 'Add';

  @override
  String get weeklySlotDays => 'Which days?';

  @override
  String get weeklySlotEndsBeforeStart => 'The end must come after the start.';

  @override
  String get weeklySlotFrom => 'From';

  @override
  String weeklySlotLine(String day, String from, String to) {
    return '${day}, ${from} to ${to}';
  }

  @override
  String get weeklySlotNoDay => 'Choose at least one day.';

  @override
  String get weeklySlotOverlap => 'This time overlaps another one on the same day.';

  @override
  String weeklySlotRemove(String slot) {
    return 'Remove ${slot}';
  }

  @override
  String get weeklySlotTo => 'To';

  @override
  String weeklySlotTooMany(String max) {
    return 'Up to ${max} times a week.';
  }

  @override
  String get weeklySlotsEdit => 'Days and times';

  @override
  String get weeklySlotsHelp => 'Anyone who sees the offer sees these times. You agree on the day together.';

  @override
  String get weeklySlotsPick => 'Tap a time to fill in when:';

  @override
  String get weeklySlotsQuestion => 'When are you available? (optional)';

  @override
  String get weeklySlotsSave => 'Save times';

  @override
  String get weeklySlotsSaved => 'Times saved.';

  @override
  String feeLayersSplit(String platform, String territory) {
    return 'Of each sale, ${platform}% goes to Arah (the same in every territory) and ${territory}% goes to the territory fund.';
  }

  @override
  String feeLayersScheduled(String percent, String date) {
    return 'Notice: Arah\'s share changes to ${percent}% on ${date}.';
  }

  @override
  String get territoryFeesLayerTitle => 'Territory share (goes to the fund)';

  @override
  String territoryFeesLayerHint(String max, String platform) {
    return 'From 0 to ${max}% per sale, on top of Arah\'s share (${platform}%), which is the same in every territory and is not changed here.';
  }

  @override
  String territoryFeesLayerTotal(String total) {
    return 'Total fee for products: ${total}%';
  }

  @override
  String get territoryFeesLayersSaved => 'Saved. It applies to orders placed from now on.';

  @override
  String get territoryFeesLayersReadOnly => 'Only the elected curators change the territory share.';

  @override
  String feeLayersSplitFixed(String platform) {
    return 'Of each sale, ${platform}% goes to Arah (the same in every territory) and the rest of the fee goes to the territory fund.';
  }

  @override
  String get territoryFeesLayersLead => 'How much each sale confirmed in the app pays in this territory and where it goes. Changes apply to orders placed after saving; earlier orders stay as they were charged.';

  @override
  String get officialAlertsSection => 'Official';

  @override
  String get officialAlertsSectionHint => 'From public agencies, while in force.';

  @override
  String get communityAlertsSection => 'From the community';

  @override
  String get communityAlertsEmpty => 'No notices from neighbors right now.';

  @override
  String get officialAlertWatch => 'Potential danger';

  @override
  String get officialAlertWarning => 'Danger';

  @override
  String get officialAlertEmergency => 'Extreme danger';

  @override
  String officialAlertUntil(String value) {
    return 'In force until ${value}';
  }

  @override
  String get officialAlertSeeFull => 'See full notice';

  @override
  String get officialAlertCallCivilDefense => 'Civil Defense 199';

  @override
  String get officialAlertCallFire => 'Fire Department 193';

  @override
  String officialAlertPhoneCopied(String number) {
    return 'Number copied: ${number}';
  }

  @override
  String get alertsUncheckedTitle => 'Could not check the official alerts';

  @override
  String alertsUncheckedBody(String sources) {
    return 'No answer right now from: ${sources}. If there is danger, call Civil Defense: 199.';
  }

  @override
  String get alertsUncheckedOffline => 'Check your connection and tap to try again. If there is danger, call Civil Defense: 199.';

  @override
  String get voteSecrecyNote => 'Nobody sees your choice in the app, only the totals. The system records who voted to prevent repeated votes. After voting, you cannot change it.';

  @override
  String get offerModeRequired => 'Choose how it is available: sell, lend, give...';

  @override
  String get walletCurrencyHelp => 'It is this territory\'s credit, to use among neighbors here.';

  @override
  String get shareAction => 'Share';

  @override
  String get shareLinkCopied => 'Link copied. Paste it on WhatsApp or anywhere you like.';

  @override
  String get inviteNeighbors => 'Invite neighbors';

  @override
  String get inviteNeighborsHint => 'Send the link to people who live here.';

  @override
  String inviteNeighborsText(String territory) {
    return 'I am on Arah, the app of ${territory}. Join and let us take care of this place together:';
  }

  @override
  String get joinTitle => 'You got an invitation';

  @override
  String joinLead(String territory) {
    return 'Enter ${territory} to see what the neighbors are up to.';
  }

  @override
  String joinContentLead(String territory) {
    return 'What you were sent is in ${territory}. Enter as a visitor to see it.';
  }

  @override
  String joinAction(String territory) {
    return 'Enter ${territory}';
  }

  @override
  String get joinNotNow => 'Not now';

  @override
  String get joinInvalid => 'This invitation no longer opens. Ask for another one.';

  @override
  String get joinFailed => 'Could not enter right now. Try again.';

  @override
  String get searchPlace => 'Place';

  @override
  String get searchAskNeighbors => 'Ask the neighbors';

  @override
  String get searchSuggestPlace => 'Suggest a place on the map';

  @override
  String distanceMeters(String value) {
    return '${value} m';
  }

  @override
  String distanceKm(String value) {
    return '${value} km';
  }

  @override
  String get createGroupWarn => 'Warn';

  @override
  String get createWarnDanger => 'Warn about a danger';

  @override
  String get createGroupBuy => 'Group purchase';

  @override
  String get productNoPhotoTitle => 'Publish without a photo?';

  @override
  String get productNoPhotoBody => 'Products with a photo appear first in the Market and help buyers decide.';

  @override
  String get productNoPhotoAdd => 'Add photo';

  @override
  String get productNoPhotoPublish => 'Publish anyway';

  @override
  String get productLinkMissing => 'This product is no longer for sale.';

  @override
  String get projectPublicOff => 'Show to people without an account';

  @override
  String get projectPublicOffHint => 'Creates a page anyone with the link can read.';

  @override
  String get projectPublicOn => 'Public page is on';

  @override
  String get projectPublicOnHint => 'Anyone with the link sees the project. Tap to turn it off.';

  @override
  String get projectPublicConfirmTitle => 'Open a public page?';

  @override
  String get projectPublicConfirmBody => 'Anyone with the link will see the title, goal, cover photo, steps and what is missing. Participants, offers and location are not shown. Check that the text and photo can be seen by everyone.';

  @override
  String get projectPublicConfirmAction => 'Open page';

  @override
  String get todayTitle => 'Today in the territory';

  @override
  String get todayProjectNeeds => 'Needs help';

  @override
  String mapClusterLabel(String count) {
    return '${count} places together. Tap to zoom in.';
  }

  @override
  String get welcomeStepsTitle => 'Start with something small';

  @override
  String get welcomeHello => 'Say hello';

  @override
  String get welcomeHelloHint => 'One line so neighbors know you arrived.';

  @override
  String get welcomeHelloText => 'Hi, neighbors! I just arrived here.';

  @override
  String get welcomeInterests => 'Choose interests';

  @override
  String get welcomeInterestsHint => 'To see first what suits you.';

  @override
  String get welcomePlace => 'Tell about a place you love';

  @override
  String get welcomePlaceHint => 'A photo and why it is special.';

  @override
  String get welcomePlaceText => 'A place here that I really like: ';

  @override
  String get notifMarketplace => 'Market, requests and projects that match what you offer';

  @override
  String get insightsSameAsBefore => 'same as last month';

  @override
  String insightsUpBy(String value) {
    return '↑ ${value} since last month';
  }

  @override
  String insightsDownBy(String value) {
    return '↓ ${value} since last month';
  }

  @override
  String insightsMeasuringSince(String month) {
    return 'Measuring since ${month}. The comparison shows up the following month.';
  }
}
