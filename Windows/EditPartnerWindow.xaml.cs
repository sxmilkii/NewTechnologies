using NewTechnologies.Model;
using System;
using System.Linq;
using System.Windows;

namespace NewTechnologies
{
    public partial class EditPartnerWindow : Window
    {
        private ModulyEntities _context;
        private Partners _partner;
        private Directors _director;
        private bool _isNew;
        private Action _onSaveCallback;

        public EditPartnerWindow(Partners partner = null, Action onSaveCallback = null)
        {
            InitializeComponent();
            _context = new ModulyEntities();
            _onSaveCallback = onSaveCallback;

            PartnerTypeComboBox.ItemsSource = _context.PartnerTypes.ToList();

            if (partner == null)
            {
                _isNew = true;
                Title = "Добавление партнера";
            }
            else
            {
                _isNew = false;
                Title = "Редактирование партнера";
                LoadPartnerData(partner);
            }
        }

        private void LoadPartnerData(Partners partner)
        {
            _partner = partner;

            PartnerNameTextBox.Text = partner.Name;
            PartnerTypeComboBox.SelectedValue = partner.PartnerTypeID;
            RatingTextBox.Text = partner.Rating.ToString();

            // Адрес
            if (partner.AddressID != 0)
            {
                var address = _context.Addresses.Find(partner.AddressID);
                AddressTextBox.Text = address != null
                    ? $"{address.Street} {address.HouseNumber}"
                    : "";
            }

            PhoneTextBox.Text = partner.PhoneNumber;
            EmailTextBox.Text = partner.Email;
            INNTextBox.Text = partner.INN;

            if (partner.DirectorID != 0)
            {
                _director = _context.Directors.Find(partner.DirectorID);
                if (_director != null)
                {
                    SurnameTextBox.Text = _director.Surname;
                    NameTextBox.Text = _director.Name;
                    MiddleNameTextBox.Text = _director.MiddleName;
                }
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(PartnerNameTextBox.Text))
                {
                    MessageBox.Show("Наименование партнера обязательно для заполнения", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (PartnerTypeComboBox.SelectedItem == null)
                {
                    MessageBox.Show("Выберите тип партнера", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (string.IsNullOrWhiteSpace(RatingTextBox.Text) ||
                    !int.TryParse(RatingTextBox.Text, out int rating) || rating < 0)
                {
                    MessageBox.Show("Рейтинг должен быть целым неотрицательным числом", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (_isNew)
                {
                    _partner = new Partners();
                    _director = new Directors();
                }

                // Заполняем данные директора
                _director.Surname = SurnameTextBox.Text ?? "";
                _director.Name = NameTextBox.Text ?? "";
                _director.MiddleName = MiddleNameTextBox.Text ?? "";

                // Заполняем данные партнера
                _partner.Name = PartnerNameTextBox.Text;
                _partner.PartnerTypeID = (int)((PartnerTypeComboBox.SelectedItem as PartnerTypes)?.PartnerTypeID);
                _partner.Rating = rating;

                // Адрес - упрощённо создаём новый
                if (!string.IsNullOrWhiteSpace(AddressTextBox.Text))
                {
                    var address = new Addresses
                    {
                        Street = AddressTextBox.Text,
                        HouseNumber = 1,
                        CityID = 1,
                        RegionID = 1,
                        IndexID = 1
                    };
                    _context.Addresses.Add(address);
                    _context.SaveChanges();
                    _partner.AddressID = address.AddressID;
                }

                _partner.PhoneNumber = PhoneTextBox.Text ?? "";
                _partner.Email = EmailTextBox.Text ?? "";
                _partner.INN = INNTextBox.Text ?? "";

                if (_isNew)
                {
                    // Сначала сохраняем директора
                    _context.Directors.Add(_director);
                    _context.SaveChanges();

                    // Затем партнера с ID директора
                    _partner.DirectorID = _director.DirectorID;
                    _context.Partners.Add(_partner);
                }
                else
                {
                    // Обновляем существующего директора
                    _context.SaveChanges();
                }

                _context.SaveChanges();
                _onSaveCallback?.Invoke();
                DialogResult = true;
                Close();
            }
            catch (System.Data.Entity.Validation.DbEntityValidationException ex)
            {
                string errorMessage = "Ошибки валидации:\n";
                foreach (var validationError in ex.EntityValidationErrors)
                {
                    foreach (var error in validationError.ValidationErrors)
                    {
                        errorMessage += $"• {error.PropertyName}: {error.ErrorMessage}\n";
                    }
                }
                MessageBox.Show(errorMessage, "Ошибка валидации",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}\n{ex.InnerException?.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}