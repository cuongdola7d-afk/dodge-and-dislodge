using System;
using System.Threading.Tasks;
using Unity.Services.Multiplayer;

namespace DodgeDislodge.M0a
{
    // Small boundary around the MPS handle so lifecycle races can be exercised without contacting UGS.
    public interface IM0aRoomSession
    {
        ISession Session { get; }
        bool IsMember { get; }
        bool IsHost { get; }
        SessionState State { get; }
        event Action Deleted;
        event Action Removed;
        event Action<SessionState> StateChanged;
        event Action<string> HostChanged;
        event Action NetworkDisconnected;
        Task LeaveAsync();
        Task DeleteAsync();
        Task StopNetworkAsync();
    }

    public sealed class M0aRoomLifetime
    {
        public const string RoomClosedMessage = "Ch\u1ee7 ph\u00f2ng \u0111\u00e3 \u0111\u00f3ng ph\u00f2ng";
        public enum ExitReason { LocalLeave, SessionGone, Removed, RoomDeleted }

        private sealed class Room
        {
            public IM0aRoomSession Handle;
            public bool Creator;
            public bool LeaveOnly;
            public ExitReason Reason;
            public TaskCompletionSource<bool> Exit;
            public Action Deleted;
            public Action Removed;
            public Action<SessionState> StateChanged;
            public Action<string> HostChanged;
            public Action NetworkDisconnected;
        }

        private Room _room;
        private bool _disposed;
        private readonly Action<string> _status;
        private readonly Action _resetUi;
        private readonly Action<Exception> _warning;
        private readonly Func<bool> _recoverRemoved;

        public M0aRoomLifetime(Action<string> status, Action resetUi, Action<Exception> warning, Func<bool> recoverRemoved = null)
        {
            _status = status;
            _resetUi = resetUi;
            _warning = warning;
            _recoverRemoved = recoverRemoved;
        }

        public bool HasRoom => _room != null;
        public bool IsCleaning => _room?.Exit != null;
        public bool IsCreator => _room?.Creator == true;
        // Hide room code/roster and disable player input as soon as retirement starts, before any await.
        public IM0aRoomSession Current => IsCleaning ? null : _room?.Handle;

        public void Attach(IM0aRoomSession handle, bool creator)
        {
            if (_disposed || HasRoom) throw new InvalidOperationException("A room is already active or cleaning up.");
            var room = new Room { Handle = handle, Creator = creator };
            _room = room;
            room.Deleted = () => { if (IsCurrent(room)) _ = ExitAsync(room, ExitReason.RoomDeleted); };
            room.Removed = () => { if (IsCurrent(room) && _recoverRemoved?.Invoke() != true) _ = ExitAsync(room, ExitReason.Removed); };
            room.StateChanged = state =>
            {
                if (!IsCurrent(room) || room.Exit != null) return;
                if (state == SessionState.Deleted) _ = ExitAsync(room, ExitReason.RoomDeleted);
                else if (state == SessionState.Disconnected)
                    _status?.Invoke("Session connection interrupted.");
            };
            room.NetworkDisconnected = () =>
            {
                if (IsCurrent(room) && room.Exit == null)
                    _status?.Invoke("Network connection interrupted.");
            };
            room.HostChanged = _ =>
            {
                // Election is not a close instruction, and does not change who originally created this room.
                if (IsCurrent(room) && room.Exit == null)
                    _status?.Invoke("Session owner changed. Room remains open.");
            };
            handle.Deleted += room.Deleted;
            handle.Removed += room.Removed;
            handle.StateChanged += room.StateChanged;
            handle.HostChanged += room.HostChanged;
            handle.NetworkDisconnected += room.NetworkDisconnected;
        }

        public IM0aRoomSession SuspendForRecovery()
        {
            if (_room == null || IsCleaning) return null;
            var handle = _room.Handle;
            Detach(_room);
            _room = null;
            return handle; // Does not Leave/Delete/stop; caller retires networking before rebinding.
        }
        public Task ExitMatchAsync()
        {
            if (_room != null) _room.LeaveOnly = true;
            return ExitAsync();
        }
        public Task ExitAsync(ExitReason reason = ExitReason.LocalLeave) =>
            _room == null ? Task.CompletedTask : ExitAsync(_room, reason);

        private bool IsCurrent(Room room) => !_disposed && ReferenceEquals(_room, room);

        private Task ExitAsync(Room room, ExitReason reason)
        {
            if (!ReferenceEquals(_room, room)) return Task.CompletedTask;
            // A queued terminal callback can upgrade an exit already in flight, but cannot start another cleanup.
            if ((int)reason > (int)room.Reason) room.Reason = reason;
            if (room.Exit != null) return room.Exit.Task;
            room.Exit = new TaskCompletionSource<bool>();
            Detach(room);
            if (!_disposed)
            {
                _resetUi?.Invoke();
                _status?.Invoke(reason == ExitReason.RoomDeleted ? RoomClosedMessage : "Leaving room...");
            }
            _ = CleanupAsync(room);
            return room.Exit.Task;
        }

        private static void Detach(Room room)
        {
            room.Handle.Deleted -= room.Deleted;
            room.Handle.Removed -= room.Removed;
            room.Handle.StateChanged -= room.StateChanged;
            room.Handle.HostChanged -= room.HostChanged;
            room.Handle.NetworkDisconnected -= room.NetworkDisconnected;
        }

        private async Task CleanupAsync(Room room)
        {
            Exception backendError = null;
            try
            {
                // MPS 2.3.3 can emit Deleted while State still says Connected and IsMember is true.
                // Do not issue RemovePlayer/Delete requests against a room already known to be gone.
                if (room.Reason == ExitReason.LocalLeave && room.Handle.State != SessionState.Deleted && room.Handle.IsMember)
                {
                    if (room.Creator && room.Handle.IsHost && !room.LeaveOnly) await room.Handle.DeleteAsync();
                    else await room.Handle.LeaveAsync();
                }
            }
            catch (SessionException exception) when (exception.Error == SessionError.SessionNotFound || exception.Error == SessionError.SessionDeleted)
            {
                // A close racing a local Leave is terminal, not a retryable room handle.
                if ((int)room.Reason < (int)ExitReason.SessionGone) room.Reason = ExitReason.SessionGone;
            }
            catch (Exception exception)
            {
                backendError = exception;
                _warning?.Invoke(exception);
            }
            finally
            {
                // Always finish local cleanup, even when the backend operation failed.
                try { await room.Handle.StopNetworkAsync(); }
                catch (Exception exception) { _warning?.Invoke(exception); }
                finally
                {
                    if (ReferenceEquals(_room, room))
                    {
                        _room = null;
                        if (!_disposed)
                        {
                            _resetUi?.Invoke();
                            var message = room.Reason == ExitReason.RoomDeleted ? RoomClosedMessage
                                : room.Reason == ExitReason.Removed ? "You are no longer a room member."
                                : room.Reason == ExitReason.SessionGone ? "Ph\u00f2ng kh\u00f4ng c\u00f2n t\u1ed3n t\u1ea1i."
                                : "Room left. Create or join another room.";
                            if (backendError != null && room.Reason == ExitReason.LocalLeave)
                                message += " Backend cleanup failed: " + backendError.Message;
                            _status?.Invoke(message);
                        }
                    }
                    room.Exit.TrySetResult(true);
                }
            }
        }

        public Task DisposeAsync()
        {
            _disposed = true;
            return ExitAsync();
        }
    }
}
