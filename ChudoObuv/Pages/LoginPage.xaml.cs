using ChudoObuv.Data;
using ChudoObuv.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ChudoObuv.Pages
{
    public partial class LoginPage : Page
    {
        public LoginPage()
        {
            InitializeComponent();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e) => TryLogin();

        private void LoginTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) TryLogin();
        }

        private void TryLogin()
        {
            string login = LoginTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(login))
            {
                MessageBox.Show(
                    "Поле логина не заполнено.\nВведите логин из списка пользователей (например: asidorova, papetrov, isivanov).",
                    "Ошибка ввода",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            try
            {
                using var context = new ChudoObuvContext();
                var user = context.Users
                    .Include(u => u.Role)
                    .FirstOrDefault(u => u.Login == login);

                if (user == null)
                {
                    MessageBox.Show(
                        $"Пользователь с логином «{login}» не найден.\nПроверьте правильность ввода логина без пробелов и повторите попытку.",
                        "Ошибка авторизации",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    return;
                }

                AppSession.CurrentUser = user;
                if (Application.Current.MainWindow is MainWindow mw)
                {
                    mw.UpdateHeaderState();
                    while (mw.MainFrame.CanGoBack)
                    {
                        mw.MainFrame.RemoveBackEntry();
                    }
                    mw.MainFrame.Navigate(new CatalogPage());
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения к базе данных:\n{ex.Message}", "Ошибка системы", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

