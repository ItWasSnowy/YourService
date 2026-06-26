using System.ComponentModel.DataAnnotations;

namespace YourService.ViewModels
{
    public class CreateOrderViewModel
    {
        [Required(ErrorMessage = "Выберите клиента")]
        [Display(Name = "Клиент")]
        public int ClientId { get; set; }

        [Required(ErrorMessage = "Введите модель устройства")]
        [Display(Name = "Модель устройства")]
        public string DeviceModel { get; set; } = string.Empty;

        [Required(ErrorMessage = "Введите серийный номер")]
        [Display(Name = "Серийный номер")]
        public string DeviceSerial { get; set; } = string.Empty;

        [Required(ErrorMessage = "Опишите проблему")]
        [Display(Name = "Описание проблемы")]
        public string ProblemDescription { get; set; } = string.Empty;
    }
}
