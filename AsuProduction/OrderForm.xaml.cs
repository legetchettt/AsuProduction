using AsuProduction.Data;
using AsuProduction.Models;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AsuProduction
{
    public partial class OrderForm : Window
    {
        private AppDbContext _db = new AppDbContext();
        private Order? _editOrder;

        public OrderForm()
        {
            InitializeComponent();
            DeliveryDatePicker.SelectedDate = DateTime.UtcNow.AddDays(30); 
            Title = "Новый заказ";
        }

        public OrderForm(int orderId)
        {
            InitializeComponent();
            Title = "Редактирование заказа";
            FormTitle.Text = "Редактирование заказа";

            _editOrder = _db.Orders.Find(orderId);
            if (_editOrder == null) return;

            NumberBox.Text = _editOrder.Number;
            CustomerBox.Text = _editOrder.Customer;
            DeliveryDatePicker.SelectedDate = _editOrder.DeliveryDate;
            NotesBox.Text = _editOrder.Notes;

            SelectComboByText(EquipmentTypeBox, _editOrder.EquipmentType);
            SelectComboByText(MachineModelBox, _editOrder.MachineModel);
        }

        private static void SelectComboByText(ComboBox box, string? value)
        {
            if (string.IsNullOrEmpty(value)) return;
            foreach (ComboBoxItem item in box.Items)
                if (item.IsEnabled && item.Content?.ToString() == value)
                { box.SelectedItem = item; return; }
        }

        private bool Validate()
        {
            bool ok = true;
            ok &= ValidateTextBox(NumberBox, !string.IsNullOrWhiteSpace(NumberBox.Text));
            ok &= ValidateTextBox(CustomerBox, !string.IsNullOrWhiteSpace(CustomerBox.Text));
            ok &= ValidateCombo(EquipmentTypeBox, EquipmentTypeBox.SelectedItem is ComboBoxItem { IsEnabled: true });
            ok &= ValidateCombo(MachineModelBox, MachineModelBox.SelectedItem is ComboBoxItem { IsEnabled: true });

            if (!ok)
                MessageBox.Show("Заполните все обязательные поля.", "Проверка данных",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            return ok;
        }

        private static bool ValidateTextBox(TextBox box, bool valid)
        {
            box.BorderBrush = valid
                ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2D3448"))
                : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E53E3E"));
            return valid;
        }

        private static bool ValidateCombo(ComboBox box, bool valid)
        {
            box.BorderBrush = valid
                ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2D3448"))
                : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E53E3E"));
            return valid;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!Validate()) return;

            string number = NumberBox.Text.Trim();
            string customer = CustomerBox.Text.Trim();
            string equipType = (EquipmentTypeBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "";
            string machine = (MachineModelBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "";
            DateTime delivery = (DeliveryDatePicker.SelectedDate ?? DateTime.UtcNow.AddDays(30))
                                    .ToUniversalTime(); // ← конвертируем в UTC
            string notes = NotesBox.Text.Trim();

            if (_editOrder == null)
            {
                _db.Orders.Add(new Order
                {
                    Number = number,
                    Customer = customer,
                    EquipmentType = equipType,
                    MachineModel = machine,
                    DeliveryDate = delivery,
                    Notes = notes,
                    Status = "Новый",
                    CreatedDate = DateTime.UtcNow  
                });
                _db.SaveChanges();
                MessageBox.Show($"Заказ {number} создан!", "АСУ",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                _editOrder.Number = number;
                _editOrder.Customer = customer;
                _editOrder.EquipmentType = equipType;
                _editOrder.MachineModel = machine;
                _editOrder.DeliveryDate = delivery;
                _editOrder.Notes = notes;
                _db.SaveChanges();
                MessageBox.Show($"Заказ {number} обновлён!", "АСУ",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }

            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}