"""Source contract checks only. Does not compile C# or exercise Unity/networking."""
from pathlib import Path
import re

root = Path(__file__).resolve().parents[1]
def read(path):
    return (root / path).read_text(encoding="utf-8-sig")

controller = read("Assets/Scripts/M0a/M0aSessionController.cs")
handler = read("Assets/Scripts/M0c/M0cSessionRecovery.cs")
shutdown = read("Assets/Scripts/M0a/M0aSdkRoomSession.cs")
diagnostic = read("Assets/Scripts/M6a/M6aJoinDiagnostic.cs")
checks = {
    "AB accepts 4000/12000 with 4000 default": 'value=="12000"' in diagnostic and 'return 12000' in diagnostic and 'return 4000' in diagnostic,
    "diagnostic forces four fresh attempts": 'M6aJoinDiagnostic.Enabled ? 4 :' in handler,
    "native settings read; reject only after Start drained": 'settings.GetNetworkConfigParameters()' in handler and 'await starting;\n                VerifyDriverPolicy(true);' in handler and 'if (required && !matches)' in handler,
    "no post-Start component configuration": 'ConfigureTransport();' not in handler.split('var starting = Inner.StartAsync(configuration);')[1].split('private void ConfigureTransport()')[0],
    "Cancel still retires generation and leaves tracked drain": '++_connectionGeneration;' in controller and '_connectionScope?.Retire(true);' in controller and 'return _uiConnectTask = RunAsync' in controller,
    "cleanup failure blocks new connection": '_busy || _connectCleanupFailed' in controller and 'failed-attempt-cleanup-incomplete/retry-locked' in controller,
    "membership reconciliation includes returned handle": 'RemoveOwnMembershipAsync(connected.Id, PlayerId)' in controller,
    "pending SDK stop retained and blocks completion": 'PendingStops.TryGetValue(netcode, out stopping)' in shutdown and 'if (stopping != null && !stopping.IsCompleted)' in shutdown,
    "Ready and authority match-start guards": 'M6aJoinDiagnostic.BlocksMatch' in read('Assets/Scripts/M6a/M6aRoomPresenter.cs') and '!DodgeDislodge.M6a.M6aJoinDiagnostic.BlocksMatch&&next.Phase' in read('Assets/Scripts/M4a/M4aMatchLoop.cs'),
    "15s recovery and 3s countdown retained": 'ReconnectSeconds = 15, ResumeSeconds = 3, LeaseSeconds = 2' in read('Assets/Scripts/M0c/M0cRecoveryRules.cs'),
}
for name, passed in checks.items():
    print(('PASS' if passed else 'FAIL') + ' source contract: ' + name)
assert all(checks.values()), 'Source contract failed'
print('Source checks only; compile/Unity regression/build/two-PC GUI NOT RUN.')
