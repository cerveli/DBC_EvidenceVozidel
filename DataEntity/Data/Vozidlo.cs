using PropertyChanged;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DataEntity;

public enum DruhVozidla
{
    [Description("Osobní automobil")] Osobni = 1,
    [Description("Autobus")] Autobus = 2
}

[AddINotifyPropertyChangedInterface]
[Table("VOZIDLO")]
public class Vozidlo : BaseModel
{
    [Key, Column("id_vozidla")]
    public int VozidloId { get; set; }

    [Required(ErrorMessage = "Zadejte SPZ.")]
    [RegularExpression("^[A-Z0-9]{2,12}$", ErrorMessage = "SPZ musí obsahovat 2 až 12 písmen nebo číslic.")]
    [MaxLength(12), Column("spz")]
    public string Spz { get; set; } = "";

    [EnumDataType(typeof(DruhVozidla), ErrorMessage = "Vyberte typ vozidla.")]
    [Column("typ_vozidla")]
    public DruhVozidla TypVozidla { get; set; }

    public virtual ObservableCollection<Parkovani> Pobyty { get; set; } = new();
}
