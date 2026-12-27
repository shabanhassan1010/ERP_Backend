namespace ErpSystem.Domain.Models.Common;

// The four audit columns that most tables share. abstract: it is never a table by itself.
public abstract class AuditableEntity
{
    public DateTime CreatedAt { get; set; }   // UTC, filled by the database

    // Employee ids. Null when the system did it. Filled in the login step, when we know who is signed in.
    public int? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int? UpdatedBy { get; set; }
}
