namespace NIAdminV1Client.Panes;

/// <summary>
/// Common contract for the per-service panes (NIAdminV1Pane, NIECheckPane, NIBankECheckPane) shown after a
/// successful login, so MainWindow can wire up "return to login" generically instead of one handler per type.
/// </summary>
public interface ILoggedInPane
{
    event Action? LogoutRequested;
}
