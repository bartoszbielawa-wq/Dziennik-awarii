using System.Windows;
using System.Windows.Controls;

namespace Dziennik_awarii
{
    public partial class LoginWindow : Window
    {
        public string SelectedRole { get; private set; } = string.Empty;

        public LoginWindow()
        {
            InitializeComponent();
            // Ensure a default selection so SelectedRole is not empty
            RoleInput.SelectedIndex = 0;
            // Focus on user input
            Loaded += (s, e) => RoleInput.Focus();
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            var selectedItem = RoleInput.SelectedItem as ComboBoxItem;
            var typed = RoleInput.Text;
            SelectedRole = !string.IsNullOrWhiteSpace(typed)
                ? typed
                : (selectedItem != null ? selectedItem.Content?.ToString() : string.Empty);
            if (string.IsNullOrWhiteSpace(SelectedRole))
            {
                MessageBox.Show("Podaj u¿ytkownika.", "B³¹d", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            DialogResult = true;
            Close();
        }
    }
}
