using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using TwoBAble.Core.Operations;
using TwoBAble.Data.Persistence;

namespace TwoBAble.Web.Pages.Expenses;

[Authorize(Policy = "OfficeStaff")]
[RequestSizeLimit(110 * 1024 * 1024)]
[RequestFormLimits(MultipartBodyLengthLimit = 110 * 1024 * 1024)]
public sealed class CreateModel(SchoolDbContext db, IWebHostEnvironment environment) : PageModel
{
    private const long MaxFileBytes = 10 * 1024 * 1024;
    private const int MaxAttachmentCount = 10;
    private static readonly HashSet<string> AllowedExtensions = [".pdf", ".jpg", ".jpeg", ".png"];

    [BindProperty] public ExpenseInput Input { get; set; } = new();
    public IReadOnlyList<MaintenanceWorkOrder> WorkOrders { get; private set; } = [];

    public async Task OnGetAsync(Guid? workOrderId, CancellationToken cancellationToken)
    {
        Input.ExpenseDate = DateOnly.FromDateTime(DateTime.Today);
        Input.Category = ExpenseCategory.RepairsAndMaintenance;
        Input.PaymentMethod = ExpensePaymentMethod.Cash;
        Input.MaintenanceWorkOrderId = workOrderId;
        await LoadWorkOrdersAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        ValidateAttachments();
        if (Input.Amount is null or <= 0 or > 9999999999.99m) ModelState.AddModelError("Input.Amount", "Enter an amount greater than zero and within the supported limit.");
        if (Input.ExpenseDate is null) ModelState.AddModelError("Input.ExpenseDate", "Enter the expense date.");
        if (!ModelState.IsValid)
        {
            await LoadWorkOrdersAsync(cancellationToken);
            return Page();
        }
        if (Input.MaintenanceWorkOrderId is not null && !await db.MaintenanceWorkOrders.AnyAsync(x => x.Id == Input.MaintenanceWorkOrderId, cancellationToken))
            ModelState.AddModelError("Input.MaintenanceWorkOrderId", "Choose a valid maintenance work order.");
        if (!ModelState.IsValid)
        {
            await LoadWorkOrdersAsync(cancellationToken);
            return Page();
        }
        var next = await db.Database.SqlQueryRaw<long>("SELECT nextval('expense_number_seq') AS \"Value\"").SingleAsync(cancellationToken);
        var entry = new ExpenseEntry
        {
            ExpenseNumber = $"2BA-EXP-{DateTime.UtcNow.Year}-{next:D6}", ExpenseDate = Input.ExpenseDate!.Value,
            Category = Input.Category, Payee = Input.Payee.Trim(), Description = Input.Description.Trim(), Amount = Input.Amount!.Value,
            PaymentMethod = Input.PaymentMethod, ReferenceNumber = Clean(Input.ReferenceNumber),
            MaintenanceWorkOrderId = Input.MaintenanceWorkOrderId,
            RecordedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier), CreatedAtUtc = DateTime.UtcNow
        };
        var savedFiles = new List<string>();
        try
        {
            await SaveAttachmentsAsync(entry, savedFiles, cancellationToken);
            db.ExpenseEntries.Add(entry);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            foreach (var filePath in savedFiles)
                if (System.IO.File.Exists(filePath)) System.IO.File.Delete(filePath);
            throw;
        }
        TempData["SuccessMessage"] = $"Expense {entry.ExpenseNumber} recorded.";
        return entry.MaintenanceWorkOrderId is Guid workOrderId
            ? RedirectToPage("/Maintenance/Details", new { id = workOrderId })
            : RedirectToPage("Index");
    }

    private async Task LoadWorkOrdersAsync(CancellationToken cancellationToken) =>
        WorkOrders = await db.MaintenanceWorkOrders.AsNoTracking()
            .Where(x => x.Status != MaintenanceStatus.Cancelled)
            .OrderByDescending(x => x.ReportedOn).Take(250).ToListAsync(cancellationToken);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private void ValidateAttachments()
    {
        var files = Input.InvoiceFiles.Where(x => x is not null && x.Length > 0).ToList();
        if (files.Count > MaxAttachmentCount)
            ModelState.AddModelError("Input.InvoiceFiles", $"Attach no more than {MaxAttachmentCount} invoice files to one expense.");
        foreach (var file in files)
        {
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
                ModelState.AddModelError("Input.InvoiceFiles", $"{Path.GetFileName(file.FileName)}: only PDF, JPG, and PNG files are accepted.");
            if (file.Length > MaxFileBytes)
                ModelState.AddModelError("Input.InvoiceFiles", $"{Path.GetFileName(file.FileName)}: each file must be 10 MB or smaller.");
        }
    }

    private async Task SaveAttachmentsAsync(ExpenseEntry entry, List<string> savedFiles, CancellationToken cancellationToken)
    {
        var folder = Path.Combine(environment.ContentRootPath, "App_Data", "ExpenseDocuments");
        foreach (var upload in Input.InvoiceFiles.Where(x => x is not null && x.Length > 0))
        {
            var extension = Path.GetExtension(upload.FileName).ToLowerInvariant();
            var storageName = $"{Guid.NewGuid():N}{extension}";
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, storageName);
            await using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
                await upload.CopyToAsync(stream, cancellationToken);
            savedFiles.Add(path);
            var originalName = Path.GetFileName(upload.FileName);
            originalName = new string(originalName.Where(character => !char.IsControl(character)).ToArray());
            if (originalName.Length > 255) originalName = originalName[..255];
            entry.Attachments.Add(new ExpenseAttachment
            {
                OriginalFileName = string.IsNullOrWhiteSpace(originalName) ? "invoice" + extension : originalName,
                StorageFileName = storageName,
                ContentType = extension switch { ".pdf" => "application/pdf", ".png" => "image/png", _ => "image/jpeg" },
                FileLength = upload.Length,
                UploadedAtUtc = DateTime.UtcNow,
                UploadedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            });
        }
    }

    public sealed class ExpenseInput
    {
        public DateOnly? ExpenseDate { get; set; }
        public ExpenseCategory Category { get; set; }
        [Required, StringLength(160)] public string Payee { get; set; } = string.Empty;
        [Required, StringLength(500)] public string Description { get; set; } = string.Empty;
        public decimal? Amount { get; set; }
        public ExpensePaymentMethod PaymentMethod { get; set; }
        [StringLength(100)] public string? ReferenceNumber { get; set; }
        public Guid? MaintenanceWorkOrderId { get; set; }
        public List<IFormFile> InvoiceFiles { get; set; } = [];
    }
}
