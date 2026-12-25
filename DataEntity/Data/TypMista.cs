using PropertyChanged;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DataEntity;

[AddINotifyPropertyChangedInterface]
[Table("TYP_MISTA")]
public class TypMista : BaseModel
{
    public const int Bezne = 1, Ztp = 2, Autobus = 3;

    [Key, DatabaseGenerated(DatabaseGeneratedOption.None), Column("id_typu_mista")]
    public int TypMistaId { get; set; }

    [Required, MaxLength(20), Column("nazev_typu")]
    public string NazevTypu { get; set; } = "";

    [Range(1, int.MaxValue, ErrorMessage = "Počet míst musí být kladné celé číslo.")]
    [Column("pocet_mist")]
    public int PocetMist { get; set; }

    [Range(typeof(decimal), "0.01", "99999999.99", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Sazba musí být v rozmezí 0,01 až 99 999 999,99 Kč.")]
    [Column("hodinova_sazba", TypeName = "decimal(10,2)")]
    public decimal HodinovaSazba { get; set; }

    public virtual ObservableCollection<Parkovani> Pobyty { get; set; } = new();
}
