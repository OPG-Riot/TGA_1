using System.Windows;
using System.Windows.Controls;

namespace WpfApp1.Pages
{
    public partial class AdminPage : Page
    {
        public AdminPage()
        {
            InitializeComponent();
        }

        private void BtnUsers_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new Tables.UsersTabPage());
        }

        private void BtnCategories_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new Tables.CategoryTabPage());
        }

        private void BtnPayments_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new Tables.PaymentTabPage()); // пока заглушка, добавим позже
        }

        private void BtnDiagram_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new DiagramPage()); // заглушка-страница, добавим позже
        }
    }
}
