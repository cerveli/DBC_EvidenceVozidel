using PropertyChanged;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DataEntity;

[AddINotifyPropertyChangedInterface]
[Table("PARKOVANI")]
public class Parkovani : BaseModel, IValidatableObject
{
    [Key, Column("id_parkovani")]
    public int ParkovaniId { get; set; }

    [Column("id_vozidla")]
    public int VozidloId { get; set; }
    [ForeignKey(nameof(VozidloId))]
    public virtual Vozidlo Vozidlo { get; set; } = null!;

    [Column("id_typu_mista")]
    public int TypMistaId { get; set; }
    [ForeignKey(nameof(TypMistaId))]
    public virtual TypMista TypMista { get; set; } = null!;

    [Column("cas_prijezdu")]
    public DateTime CasPrijezdu { get; set; }

    [Column("cas_odjezdu")]
    public DateTime? CasOdjezdu { get; set; }

    [Column("zaplaceno")]
    public bool Zaplaceno { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CasPrijezdu == default)
            yield return new ValidationResult("Čas příjezdu je povinný.");
        if (CasOdjezdu <= CasPrijezdu)
            yield return new ValidationResult("Odjezd musí následovat po příjezdu.");
        if (CasOdjezdu.HasValue != Zaplaceno)
            yield return new ValidationResult("Potvrďte úhradu současně s odjezdem.");
    }
}
