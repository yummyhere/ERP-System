using System.Windows.Controls;
using BeamTextileERP.Domain.Security;

namespace BeamTextileERP.Wpf;

public partial class ModuleView : UserControl
{
    public ModuleView(string title, User user)
    {
        InitializeComponent();
        TitleText.Text = title;
        DescriptionText.Text = $"The {title} workspace is available for authorized Beam Textile ERP transactions.";
        StatusText.Text = user.Role.Name == "ADMIN"
            ? "Your administrator role provides access to this module subject to record-level posting rules."
            : "Your operational role provides access only to transactions permitted for operational users.";
    }
}
