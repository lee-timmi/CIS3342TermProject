using System.ComponentModel.DataAnnotations;

namespace HonestPlatesMVC.Models.Forms
{
    public class NewRestaurantForm
    {
        [Required(ErrorMessage = "Enter the restaurant's name.")]
        [StringLength(100, ErrorMessage = "The name can be up to 100 characters.")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Enter the cuisine, like Italian or Thai.")]
        [StringLength(50, ErrorMessage = "The cuisine can be up to 50 characters.")]
        public string Cuisine { get; set; }

        [Required(ErrorMessage = "Enter the street address.")]
        [StringLength(200, ErrorMessage = "The address can be up to 200 characters.")]
        public string Street { get; set; }

        [Required(ErrorMessage = "Enter the city.")]
        [StringLength(100, ErrorMessage = "The city can be up to 100 characters.")]
        public string City { get; set; }

        [Required(ErrorMessage = "Enter the state.")]
        [RegularExpression("^[A-Za-z]{2}$", ErrorMessage = "Use the 2-letter state, like PA.")]
        public string State { get; set; }

        [Required(ErrorMessage = "Enter the ZIP code.")]
        [RegularExpression("^[0-9]{5}$", ErrorMessage = "Enter a 5-digit ZIP code, like 19122.")]
        public string Zip { get; set; }

        // Optional field for phone number, but if provided, must be valid
        [Phone(ErrorMessage = "Enter a valid phone number, like 215-555-1234.")]
        [StringLength(20)]
        public string Phone { get; set; }

        [StringLength(2000, ErrorMessage = "The description can be up to 2000 characters.")]
        public string Description { get; set; }
    }
}