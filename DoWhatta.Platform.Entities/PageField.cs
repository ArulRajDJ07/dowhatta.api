using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Entities
{
    public class PageField : BaseEntity, ISoftDeletable
    {
        public bool IsDeleted { get; set; }

        public int PageSectionId { get; set; }
        public string FieldName { get; set; } // Label for the field
        public PageFieldType FieldType { get; set; } // e.g. text, radio, dropdown, date
        public string? Placeholder { get; set; }
        public string EntityFieldName { get; set; }
        public string? Tooltip { get; set; }
        public string? Value { get; set; }
        public int? DisplayOrder { get; set; } = 0;
        public bool IsRequired { get; set; } = false;
        public bool IsVisible { get; set; } = true;
        public bool IsReadOnly { get; set; } = false;
        public int? Row { get; set; }
        public int? Width { get; set; }
        public string? CssClass { get; set; } // for styling (e.g., Bootstrap)
        public string? Style { get; set; } // inline style
        public string? OptionsJson { get; set; }
        public string? ValidationRulesJson { get; set; }
        public string? RenderConditionExpression { get; set; }
        public bool IsActive { get; set; }
        public PageSection Section { get; set; }
    }

    public enum PageFieldType
    {
        // ==============================
        // 1 - 19 : Basic Input Controls
        // ==============================
        Label = 2,
        TextBox = 1,
        TextArea = 3,
        Password = 4,
        Email = 5,
        Number = 6,
        Date = 7,
        Time = 8,
        DateTime = 9,
        Month = 10,
        Week = 11,
        Url = 12,
        Telephone = 13,
        Search = 14,
        Color = 15,
        MaskedInput = 16,
        HtmlEditor = 17,
        ToggleSwitch = 19,

        // ==============================
        // 20 - 29 : Choice Controls
        // ==============================
        DropDown = 20,
        MultiSelect = 21,
        RadioButton = 22,
        CheckBoxSingleSelect = 23,
        CheckBoxMultiSelect = 24,
        AutoComplete = 26,
        TagInput = 27,
        ChipList = 28,

        // ==============================
        // 30 - 39 : File and Media Inputs
        // ==============================
        FileUpload = 30,
        ImageUpload = 31,
        VideoUpload = 32,
        AudioUpload = 33,
        Image = 34,
        FilePreview = 35,
        DropFileArea = 36,

        // ==============================
        // 40 - 49 : Special Data Types / Numeric Extensions
        // ==============================
        Boolean = 40,
        Currency = 41,
        Percentage = 42,
        Rating = 43,
        Slider = 44,
        Range = 45,
        Stepper = 46,
        ProgressBar = 47,
        Spinner = 48,

        // ==============================
        // 50 - 59 : Layout / Structural
        // ==============================
        Divider = 50,
        SectionHeader = 51,
        Accordion = 52,
        TabControl = 53,
        Card = 54,
        Container = 55,
        Repeater = 56,
        Calendar = 57,
        Timeline = 58,

        // ==============================
        // 60 - 69 : Interactive / Composite Controls
        // ==============================
        Button = 60,
        IconButton = 61,
        Link = 62,
        Map = 63,
        QRCode = 64,
        Captcha = 65,
        SignaturePad = 66,
        CodeEditor = 67,

        // ==============================
        // 100+ : Domain-Specific Field Types
        // ==============================
        SSN = 100,
        PhoneNumber = 101,
        EmailAddress = 102,
        Height = 103,
        Aliases = 104,
        Question = 105,
        PreferredContactMethod = 106,
        ApplicantSignature = 107,
        SignerSignature = 108,
        BirthDate = 109,
        Address = 110,
        Country = 111,
        State = 112,
        ZipCode = 113,
        Gender = 114,
        MaritalStatus = 115,

        // ==============================
        // 200+ : Application-Specific / Business Fields
        // ==============================
        MealType = 200,
        Cuisine = 201,
        Price = 202,
        UserRole = 203,
        Menu = 204,
        Dish = 205,
        Inventory = 206
    }
}

