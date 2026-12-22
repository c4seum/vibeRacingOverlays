using vibeRacingOverlays.App.Core;

namespace vibeRacingOverlays.App.Widgets
{
    /// <summary>
    /// Widgets of which each column can be on or off per kind of session. The editor shows them in one table
    /// (UI/SessionColumnsTable), next to the column list with the order and the formats.
    /// </summary>
    public interface ISessionColumns
    {
        /// <summary>The columns of the table, with the name it shows (a method: properties are saved).</summary>
        IReadOnlyList<ColumnDef> SessionColumns();
        bool ShowsColumn(string key, SessionKind kind);
        void ShowColumn(string key, SessionKind kind, bool on);
    }
}
