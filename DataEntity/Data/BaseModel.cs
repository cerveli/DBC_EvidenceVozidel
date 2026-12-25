using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DataEntity;

public abstract class BaseModel : IDataErrorInfo
{
    [Timestamp, Column("verze")]
    public byte[] RowVersion { get; set; } = [];

    string IDataErrorInfo.Error => string.Empty;

    string IDataErrorInfo.this[string propertyName]
    {
        get
        {
            var property = GetType().GetProperty(propertyName);
            if (property == null) return string.Empty;
            var results = new List<ValidationResult>();
            var context = new ValidationContext(this) { MemberName = propertyName };
            Validator.TryValidateProperty(property.GetValue(this), context, results);
            return results.FirstOrDefault()?.ErrorMessage ?? string.Empty;
        }
    }

    public void Overit() => Validator.ValidateObject(this, new ValidationContext(this), true);
}
