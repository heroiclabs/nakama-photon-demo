using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Nakama;
using NakamaFriends;
using Starter;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FriendsList : MonoBehaviour
{
    [SerializeField] private CanvasGroup friendsListGroup;
    [field: SerializeField] public UIGameMenu gameMenu { get; private set; }
    [SerializeField] private FriendEntry friendPrefab;
    [SerializeField] private Transform friendsParent;
    [SerializeField] private TMP_InputField friendInputField;

    private readonly List<IApiFriend> _friends = new();
    private readonly Dictionary<string, FriendEntry> _friendEntries = new();

    // Last known presence status per user id. Entries are destroyed and recreated whenever the
    // friends list is refreshed, so this cache lets new entries show the current status immediately.
    private readonly Dictionary<string, string> _lastStatus = new();

    private bool _isRefreshing;
    private bool _isJoining;
    private GameObject _joiningOverlay;

    public enum FriendState
    {
        Friend = 0,
        InviteSent = 1,
        InviteReceived = 2,
        Blocked = 3
    }

    private void Start()
    {
        if (NakamaSingleton.Instance == null) return;

        NakamaSingleton.Instance.ReceivedStartError += OnInstanceOnReceivedStartError;
        NakamaSingleton.Instance.ReceivedStartSuccess += OnInstanceOnReceivedStartSuccess;

        // The singleton survives scene reloads (e.g. after leaving a game) and only raises
        // ReceivedStartSuccess once, so a freshly loaded scene has to initialise itself.
        if (NakamaSingleton.Instance.IsStarted)
        {
            OnInstanceOnReceivedStartSuccess(NakamaSingleton.Instance.Session);
        }
    }

    private void OnDestroy()
    {
        if (_joiningOverlay != null)
        {
            Destroy(_joiningOverlay);
        }

        if (NakamaSingleton.Instance == null) return;

        NakamaSingleton.Instance.ReceivedStartError -= OnInstanceOnReceivedStartError;
        NakamaSingleton.Instance.ReceivedStartSuccess -= OnInstanceOnReceivedStartSuccess;

        var socket = NakamaSingleton.Instance.Socket;
        if (socket == null) return;

        socket.ReceivedNotification -= OnReceivedNotification;
        socket.ReceivedStatusPresence -= OnReceivedStatusPresence;
    }

    private void OnInstanceOnReceivedStartError(Exception e)
    {
        Debug.LogException(e);
    }

    private async void OnInstanceOnReceivedStartSuccess(ISession session)
    {
        try
        {
            NakamaSingleton.Instance.Socket.ReceivedNotification += OnReceivedNotification;
            NakamaSingleton.Instance.Socket.ReceivedStatusPresence += OnReceivedStatusPresence;

            // UpdateFriendsList also follows the friends and applies their current presence.
            await UpdateFriendsList();
        }
        catch (Exception)
        {
            throw; // TODO handle exception
        }
    }

    private void OnReceivedNotification(IApiNotification notification)
    {
        switch (notification.Code)
        {
            case -2: // Incoming friend request received.
            case -3: // Outgoing friend request accepted.
                _ = UpdateFriendsList();
                break;
            case 100:
                _ = UpdateFriendsList();
                break;
        }
    }

    private void OnReceivedStatusPresence(IStatusPresenceEvent presenceEvent)
    {
        // Process leaves before joins so a status change (leave + join) ends on the new status.
        foreach (var presence in presenceEvent.Leaves)
        {
            ApplyStatus(presence.UserId, string.Empty);
        }

        foreach (var presence in presenceEvent.Joins)
        {
            ApplyStatus(presence.UserId, presence.Status);
        }
    }

    private void ApplyStatus(string userId, string status)
    {
        _lastStatus[userId] = status ?? string.Empty;

        if (_friendEntries.TryGetValue(userId, out var friendEntry))
        {
            friendEntry.SetStatus(status);
        }
    }

    // Follows all accepted friends and applies their current presence. Following an already followed
    // user is harmless, which also covers friends accepted after the initial list load.
    private async Task SyncFriendPresences()
    {
        var socket = NakamaSingleton.Instance.Socket;
        if (socket == null) return;

        var friendIds = _friends
            .Where(x => x.State == (int)FriendState.Friend)
            .Select(x => x.User.Id)
            .ToList();
        if (friendIds.Count == 0) return;

        var result = await socket.FollowUsersAsync(friendIds);

        // Only online users are returned, so everyone missing from the result is offline.
        var online = new Dictionary<string, string>();
        foreach (var presence in result.Presences)
        {
            online[presence.UserId] = presence.Status;
        }

        foreach (var friendId in friendIds)
        {
            online.TryGetValue(friendId, out var status);
            ApplyStatus(friendId, status);
        }
    }
    
    public async Task UpdateFriendsList(FriendState? state = null)
    {
        if (_isRefreshing) return;

        _isRefreshing = true;

        IApiFriendList friendList;
        
        try
        {
            friendList = await NakamaSingleton.Instance.Client.ListFriendsAsync(NakamaSingleton.Instance.Session,
                state != null ? (int)state : null, 100, string.Empty);
        }
        catch (Exception)
        {
            return;
        }
        finally
        {
            _isRefreshing = false;
        }

        foreach (var entry in _friendEntries.Values) {
            Destroy(entry.gameObject);
        }

        _friendEntries.Clear();

        _friends.Clear();
        _friends.AddRange(friendList.Friends);
        
        foreach (var friend in _friends)
        { 
            var friendEntry = Instantiate(friendPrefab, friendsParent);
            friendEntry.Init(this, friend);
            _friendEntries.Add(friend.User.Id, friendEntry);

            // Show the last known status right away instead of waiting for the next presence event.
            if (friend.State == (int)FriendState.Friend && _lastStatus.TryGetValue(friend.User.Id, out var cachedStatus))
            {
                friendEntry.SetStatus(cachedStatus);
            }
        }

        await SyncFriendPresences();
    }

    // The Join button depends on whether the local player is already in a game, so re-evaluate it.
    private void RefreshJoinButtons()
    {
        foreach (var friendEntry in _friendEntries.Values)
        {
            friendEntry.RefreshJoinButton();
        }
    }

    public void SendFriendRequest()
    {
        _ = SendFriendRequestAsync();
    }

    private async Task SendFriendRequestAsync()
    {
        var friendsToAdd = new[] { friendInputField.text };
        var session = NakamaSingleton.Instance.Session;
        try
        {
            await NakamaSingleton.Instance.Client.AddFriendsAsync(session, null, friendsToAdd);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
        
        _ = UpdateFriendsList();
        friendInputField.text = string.Empty;
    }

    public void ToggleFriendsListVisibility()
    {
        friendsListGroup.gameObject.SetActive(!friendsListGroup.gameObject.activeSelf);

        if (friendsListGroup.gameObject.activeSelf)
        {
            RefreshJoinButtons();
        }
    }

    public void HideFriendsListVisibility()
    {
        friendsListGroup.gameObject.SetActive(false);
        
    }

    public async Task JoinGame(string sessionName)
    {
        // A second click while a join is in progress would start a second runner.
        if (_isJoining) return;

        _isJoining = true;
        SetJoiningOverlayVisible(true);

        try
        {
            await gameMenu.StartGame(sessionName);
            friendsListGroup.gameObject.SetActive(false);
            await UpdateFriendsList();
        }
        finally
        {
            _isJoining = false;

            // This component may have been destroyed while joining (e.g. a scene reload).
            if (this != null)
            {
                SetJoiningOverlayVisible(false);
            }
        }
    }

    // Builds a full-screen "Joining..." popup the first time it is needed. Its dimmed background
    // is a raycast target, so it blocks every button underneath until the join finishes.
    private void SetJoiningOverlayVisible(bool visible)
    {
        if (_joiningOverlay == null)
        {
            if (!visible) return;

            _joiningOverlay = new GameObject("JoiningOverlay", typeof(Canvas), typeof(GraphicRaycaster));

            var canvas = _joiningOverlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;

            var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(_joiningOverlay.transform, false);
            var backgroundRect = (RectTransform)background.transform;
            backgroundRect.anchorMin = Vector2.zero;
            backgroundRect.anchorMax = Vector2.one;
            backgroundRect.offsetMin = Vector2.zero;
            backgroundRect.offsetMax = Vector2.zero;
            var image = background.GetComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.6f);
            image.raycastTarget = true;

            var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(background.transform, false);
            var labelRect = (RectTransform)label.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            var text = label.GetComponent<TextMeshProUGUI>();
            text.text = "Joining...";
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = 48;
            text.color = Color.white;
            text.raycastTarget = false;
        }

        _joiningOverlay.SetActive(visible);
    }
}
