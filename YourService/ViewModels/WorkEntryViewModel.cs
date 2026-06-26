using System.ComponentModel.DataAnnotations;

namespace YourService.ViewModels
{
    public class WorkEntryViewModel
    {
        public int RepairOrderId { get; set; }

        [Required(ErrorMessage = "Введите описание работы")]
        [Display(Name = "Описание работы")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Введите стоимость")]
        [Range(0, 1000000, ErrorMessage = "Некорректная стоимость")]
        [Display(Name = "Стоимость (руб.)")]
        public decimal Price { get; set; }
    }
}
