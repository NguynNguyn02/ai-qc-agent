using System;

namespace AiQc.Core.Domain;

/// <summary>
/// Base cho mọi entity nghiệp vụ: luôn có thông tin người tạo / ngày tạo / người sửa / ngày sửa.
/// Ngày giờ dùng giờ địa phương (DateTime.Now).
/// </summary>
public abstract class AuditableEntity : Entity
{
    public Guid? CreatedBy { get; set; }

    public DateTime CreatedDate { get; set; }

    public Guid? ModifiedBy { get; set; }

    public DateTime? ModifiedDate { get; set; }

    public void SetCreated(Guid? userId)
    {
        CreatedBy = userId;
        CreatedDate = DateTime.Now;
    }

    public void SetModified(Guid? userId)
    {
        ModifiedBy = userId;
        ModifiedDate = DateTime.Now;
    }
}
