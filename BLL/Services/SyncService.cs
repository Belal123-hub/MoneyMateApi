using DAL.Data;
using DTO.Category;
using DTO.Goal;
using DTO.Sync;
using DTO.Tag;
using DTO.Transaction;
using DTO.Wallet;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace BLL.Services
{
    public class SyncService : ISyncService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<SyncService> _logger;
        private readonly ISavingsGoalService _savingsGoalService;
        private readonly IWalletService _walletService;
        private readonly IWalletPermissionService _walletPermissions;

        public SyncService(
            ApplicationDbContext context,
            ILogger<SyncService> logger,
            ISavingsGoalService savingsGoalService,
            IWalletService walletService,
            IWalletPermissionService walletPermissions)
        {
            _context = context;
            _logger = logger;
            _savingsGoalService = savingsGoalService;
            _walletService = walletService;
            _walletPermissions = walletPermissions;
        }

        public async Task<SyncPushResponse> PushChangesAsync(int userId, SyncPushRequest request)
        {
            var response = new SyncPushResponse();

            if (request.Operations == null || request.Operations.Count == 0)
            {
                response.ServerTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                return response;
            }

            var affectedSavingsMonths = new HashSet<(int Year, int Month)>();
            var hadSuccessfulTransactionOp = false;

            foreach (var operation in request.Operations)
            {
                var result = new SyncOperationResult
                {
                    ResourceType = operation.ResourceType ?? string.Empty,
                    OperationType = operation.OperationType ?? string.Empty,
                    ResourceId = operation.ResourceId
                };

                var resourceType = operation.ResourceType?.Trim().ToLowerInvariant() ?? "";

                try
                {
                    await HandleOperationAsync(userId, operation, affectedSavingsMonths);
                    result.Status = "success";
                    if (resourceType == "transaction")
                        hadSuccessfulTransactionOp = true;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex,
                        "Sync operation failed. UserId: {UserId}, ResourceType: {ResourceType}, OperationType: {OperationType}, ResourceId: {ResourceId}",
                        userId, operation.ResourceType, operation.OperationType, operation.ResourceId);

                    result.Status = "failed";
                    result.Message = ex.Message;
                }

                response.Results.Add(result);
            }

            await _context.SaveChangesAsync();

            if (hadSuccessfulTransactionOp)
            {
                var utcNow = DateTime.UtcNow;
                affectedSavingsMonths.Add((utcNow.Year, utcNow.Month));

                foreach (var (year, month) in affectedSavingsMonths)
                    await _savingsGoalService.RecalculateSavingsGoalForUserMonthAsync(userId, year, month);

                await _context.SaveChangesAsync();
                response.CurrentSavingsGoal = await _savingsGoalService.GetCurrentSavingsGoalAsync(userId);
            }

            var changedResources = await GetChangesByDateAsync(userId, DateTime.UtcNow.AddMinutes(-5));
            response.Transactions = changedResources.Transactions;
            response.Wallets = changedResources.Wallets;
            response.Goals = changedResources.Goals;
            response.Categories = changedResources.Categories;
            response.Tags = changedResources.Tags;
            response.WalletMembers = changedResources.WalletMembers;
            response.ServerTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            return response;
        }

        public async Task<SyncChangesResponse> GetChangesAsync(int userId, long lastSyncUnixSeconds)
        {
            var since = DateTimeOffset.FromUnixTimeSeconds(lastSyncUnixSeconds).UtcDateTime;
            var changes = await GetChangesByDateAsync(userId, since);
            changes.ServerTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return changes;
        }

        private async Task<SyncChangesResponse> GetChangesByDateAsync(int userId, DateTime since)
        {
            var accessibleWalletIds = (await _walletService.GetAccessibleWalletIdsAsync(userId)).ToHashSet();

            var transactions = await _context.Transactions
                .Include(t => t.Tags)
                .Where(t =>
                    (t.ModifyDateTime > since || (t.DeleteDateTime.HasValue && t.DeleteDateTime > since))
                    && (t.UserId == userId || accessibleWalletIds.Contains(t.WalletId)))
                .OrderByDescending(t => t.ModifyDateTime)
                .ToListAsync();

            var wallets = await _context.Wallets
                .Where(w =>
                    accessibleWalletIds.Contains(w.Id)
                    && (w.ModifyDateTime > since || (w.DeleteDateTime.HasValue && w.DeleteDateTime > since)))
                .OrderByDescending(w => w.ModifyDateTime)
                .ToListAsync();

            var walletMembers = await _context.WalletMembers
                .Where(m =>
                    accessibleWalletIds.Contains(m.WalletId)
                    && m.ModifyDateTime > since)
                .OrderByDescending(m => m.ModifyDateTime)
                .ToListAsync();

            var goals = await _context.Goals
                .Where(g => g.UserId == userId && (g.ModifyDateTime > since || (g.DeleteDateTime.HasValue && g.DeleteDateTime > since)))
                .OrderByDescending(g => g.ModifyDateTime)
                .ToListAsync();

            var categories = await _context.Categories
                .Where(c => (c.UserId == null || c.UserId == userId) && (c.ModifyDateTime > since || (c.DeleteDateTime.HasValue && c.DeleteDateTime > since)))
                .OrderByDescending(c => c.ModifyDateTime)
                .ToListAsync();

            var tags = await _context.Tags
                .Where(t => t.UserId == userId &&
                            (t.ModifyDateTime > since || (t.DeleteDateTime.HasValue && t.DeleteDateTime > since)))
                .OrderByDescending(t => t.ModifyDateTime)
                .ToListAsync();

            var walletResponses = new List<WalletResponse>();
            foreach (var w in wallets)
                walletResponses.Add(await MapWalletAsync(w, userId));

            return new SyncChangesResponse
            {
                Transactions = transactions.Select(MapTransaction).ToList(),
                Wallets = walletResponses,
                WalletMembers = walletMembers.Select(MapWalletMember).ToList(),
                Goals = goals.Select(MapGoal).ToList(),
                Categories = categories.Select(MapCategory).ToList(),
                Tags = tags.Select(MapTag).ToList()
            };
        }

        private async Task HandleOperationAsync(int userId, SyncOperationRequest operation, HashSet<(int Year, int Month)> affectedSavingsMonths)
        {
            var resourceType = (operation.ResourceType ?? string.Empty).Trim().ToLowerInvariant();
            var operationType = (operation.OperationType ?? string.Empty).Trim().ToLowerInvariant();

            switch (resourceType)
            {
                case "transaction":
                    await HandleTransactionOperationAsync(userId, operationType, operation, affectedSavingsMonths);
                    break;
                case "wallet":
                    await HandleWalletOperationAsync(userId, operationType, operation);
                    break;
                case "goal":
                    await HandleGoalOperationAsync(userId, operationType, operation);
                    break;
                case "category":
                    await HandleCategoryOperationAsync(userId, operationType, operation);
                    break;
                case "tag":
                    await HandleTagOperationAsync(userId, operationType, operation);
                    break;
                default:
                    throw new ArgumentException($"Unsupported resource_type '{operation.ResourceType}'");
            }
        }

        private async Task HandleTagOperationAsync(int userId, string operationType, SyncOperationRequest operation)
        {
            switch (operationType)
            {
                case "create":
                {
                    var createEntity = DeserializeResource<Tag>(operation);
                    createEntity.Name = (createEntity.Name ?? string.Empty).Trim();

                    if (string.IsNullOrWhiteSpace(createEntity.Name))
                        throw new ArgumentException("Tag name cannot be empty");

                    // Duplicate protection (case-insensitive) consistent with TagService
                    var existing = await _context.Tags
                        .FirstOrDefaultAsync(t => t.UserId == userId &&
                                                 t.IsActive &&
                                                 t.Name.ToLower() == createEntity.Name.ToLower());

                    if (existing != null)
                        throw new ArgumentException($"Tag with name '{createEntity.Name}' already exists");

                    createEntity.Id = 0;
                    createEntity.UserId = userId;
                    createEntity.CreateDateTime = DateTime.UtcNow;
                    createEntity.ModifyDateTime = DateTime.UtcNow;
                    createEntity.DeleteDateTime = null;
                    createEntity.IsActive = true;

                    _context.Tags.Add(createEntity);
                    break;
                }

                case "update":
                {
                    var tag = await _context.Tags
                        .FirstOrDefaultAsync(t => t.Id == operation.ResourceId && t.UserId == userId && t.IsActive);

                    if (tag == null)
                        throw new KeyNotFoundException("Tag not found");

                    var updateEntity = DeserializeResource<Tag>(operation);
                    var newName = (updateEntity.Name ?? string.Empty).Trim();

                    if (string.IsNullOrWhiteSpace(newName))
                        throw new ArgumentException("Tag name cannot be empty");

                    // Enforce uniqueness (case-insensitive) for active tags (excluding self)
                    var existing = await _context.Tags
                        .FirstOrDefaultAsync(t => t.UserId == userId &&
                                                 t.IsActive &&
                                                 t.Id != tag.Id &&
                                                 t.Name.ToLower() == newName.ToLower());

                    if (existing != null)
                        throw new ArgumentException($"Tag with name '{newName}' already exists");

                    tag.Name = newName;
                    tag.ModifyDateTime = DateTime.UtcNow;
                    tag.DeleteDateTime = null;
                    tag.IsActive = true;
                    break;
                }

                case "delete":
                {
                    var tag = await _context.Tags
                        .FirstOrDefaultAsync(t => t.Id == operation.ResourceId && t.UserId == userId);

                    // Idempotent delete
                    if (tag == null)
                        return;

                    tag.IsActive = false;
                    tag.DeleteDateTime = DateTime.UtcNow;
                    tag.ModifyDateTime = DateTime.UtcNow;
                    break;
                }

                default:
                    throw new ArgumentException($"Unsupported operation_type '{operationType}' for tag");
            }
        }

        private async Task HandleTransactionOperationAsync(int userId, string operationType, SyncOperationRequest operation, HashSet<(int Year, int Month)> affectedSavingsMonths)
        {
            switch (operationType)
            {
                case "create":
                    Transaction createEntity;
                    try
                    {
                        createEntity = DeserializeResource<Transaction>(operation);
                    }
                    catch (Exception ex)
                    {
                        // If deserialization fails, try to create from the payload directly
                        _logger.LogWarning(ex, "Failed to deserialize transaction, trying manual creation");

                        // Create a minimal transaction from available data
                        createEntity = new Transaction
                        {
                            Name = "Synced Transaction",
                            Amount = 0,
                            Type = DTO.Enums.TransactionType.EXPENSE,
                            TransactionDate = DateTime.UtcNow
                        };

                        // Try to extract from payload if it contains JSON
                        if (!string.IsNullOrWhiteSpace(operation.Payload))
                        {
                            try
                            {
                                var tempDoc = JsonDocument.Parse(operation.Payload);
                                var root = tempDoc.RootElement;

                                if (root.TryGetProperty("name", out var nameProp))
                                    createEntity.Name = nameProp.GetString() ?? "Synced Transaction";

                                // FIXED: Better amount parsing
                                if (root.TryGetProperty("amount", out var amountProp))
                                {
                                    if (amountProp.ValueKind == JsonValueKind.Number)
                                    {
                                        createEntity.Amount = amountProp.GetDecimal();
                                    }
                                    else if (amountProp.ValueKind == JsonValueKind.String)
                                    {
                                        var amountStr = amountProp.GetString();
                                        // Try to parse with invariant culture to handle decimal points
                                        if (decimal.TryParse(amountStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var parsedAmount))
                                        {
                                            createEntity.Amount = parsedAmount;
                                        }
                                        else
                                        {
                                            _logger.LogWarning("Failed to parse amount string: {AmountStr}", amountStr);
                                        }
                                    }
                                    else if (amountProp.ValueKind == JsonValueKind.Number)
                                    {
                                        createEntity.Amount = amountProp.GetDecimal();
                                    }

                                    _logger.LogInformation("Parsed amount: {Amount} from value: {AmountValue}", createEntity.Amount, amountProp.ToString());
                                }

                                if (root.TryGetProperty("type", out var typeProp))
                                {
                                    var typeStr = typeProp.GetString() ?? "EXPENSE";
                                    createEntity.Type = typeStr.ToUpper() switch
                                    {
                                        "INCOME" => DTO.Enums.TransactionType.INCOME,
                                        "EXPENSE" => DTO.Enums.TransactionType.EXPENSE,
                                        "TRANSFER" => DTO.Enums.TransactionType.TRANSFER,
                                        _ => DTO.Enums.TransactionType.EXPENSE
                                    };
                                }
                                if (root.TryGetProperty("transactionDate", out var dateProp))
                                {
                                    if (DateTime.TryParse(dateProp.GetString(), out var txnDate))
                                        createEntity.TransactionDate = txnDate;
                                }
                                if (root.TryGetProperty("walletId", out var walletIdProp))
                                {
                                    if (walletIdProp.ValueKind == JsonValueKind.Number)
                                        createEntity.WalletId = walletIdProp.GetInt32();
                                    else if (int.TryParse(walletIdProp.GetString(), out var walletId))
                                        createEntity.WalletId = walletId;
                                }
                                if (root.TryGetProperty("categoryId", out var catIdProp))
                                {
                                    if (catIdProp.ValueKind == JsonValueKind.Number)
                                        createEntity.CategoryId = catIdProp.GetInt32();
                                    else if (int.TryParse(catIdProp.GetString(), out var catId))
                                        createEntity.CategoryId = catId;
                                }
                                if (root.TryGetProperty("note", out var noteProp))
                                    createEntity.Note = noteProp.GetString();
                            }
                            catch (Exception parseEx)
                            {
                                _logger.LogError(parseEx, "Error parsing transaction payload");
                            }
                        }
                    }

                    createEntity.Id = 0;
                    createEntity.UserId = userId;
                    createEntity.CreateDateTime = DateTime.UtcNow;
                    createEntity.ModifyDateTime = DateTime.UtcNow;
                    createEntity.DeleteDateTime = null;
                    createEntity.IsActive = true;
                    _context.Transactions.Add(createEntity);
                    AddSavingsAffectedMonth(affectedSavingsMonths, createEntity.TransactionDate);
                    break;

                case "update":
                    var transaction = await _context.Transactions
                        .FirstOrDefaultAsync(t => t.Id == operation.ResourceId && t.UserId == userId);

                    if (transaction == null)
                        throw new KeyNotFoundException($"Transaction {operation.ResourceId} not found");

                    AddSavingsAffectedMonth(affectedSavingsMonths, transaction.TransactionDate);

                    var updateEntity = DeserializeResource<Transaction>(operation);
                    transaction.Name = updateEntity.Name;
                    transaction.Amount = updateEntity.Amount;
                    transaction.Note = updateEntity.Note;
                    transaction.Type = updateEntity.Type;
                    transaction.TransactionDate = updateEntity.TransactionDate;
                    transaction.WalletId = updateEntity.WalletId;
                    transaction.CategoryId = updateEntity.CategoryId;
                    transaction.ModifyDateTime = DateTime.UtcNow;
                    transaction.DeleteDateTime = null;
                    transaction.IsActive = true;
                    AddSavingsAffectedMonth(affectedSavingsMonths, updateEntity.TransactionDate);
                    break;

                case "delete":
                    var toDelete = await _context.Transactions
                        .FirstOrDefaultAsync(t => t.Id == operation.ResourceId && t.UserId == userId);

                    if (toDelete == null)
                        return;

                    AddSavingsAffectedMonth(affectedSavingsMonths, toDelete.TransactionDate);
                    toDelete.IsActive = false;
                    toDelete.DeleteDateTime = DateTime.UtcNow;
                    toDelete.ModifyDateTime = DateTime.UtcNow;
                    break;

                default:
                    throw new ArgumentException($"Unsupported operation_type '{operationType}' for transaction");
            }
        }

        private async Task HandleWalletOperationAsync(int userId, string operationType, SyncOperationRequest operation)
        {
            switch (operationType)
            {
                case "create":
                    var createEntity = DeserializeResource<Wallet>(operation);
                    createEntity.Id = 0;
                    createEntity.UserId = userId;
                    createEntity.CreateDateTime = DateTime.UtcNow;
                    createEntity.ModifyDateTime = DateTime.UtcNow;
                    createEntity.DeleteDateTime = null;
                    _context.Wallets.Add(createEntity);
                    break;

                case "update":
                    var wallet = await _context.Wallets
                        .FirstOrDefaultAsync(w => w.Id == operation.ResourceId && w.UserId == userId);

                    if (wallet == null)
                        throw new KeyNotFoundException($"Wallet {operation.ResourceId} not found");

                    var updateEntity = DeserializeResource<Wallet>(operation);
                    wallet.Name = updateEntity.Name;
                    wallet.Currency = updateEntity.Currency;
                    wallet.Balance = updateEntity.Balance;
                    wallet.WalletTypeString = updateEntity.WalletTypeString;
                    wallet.CardNumber = updateEntity.CardNumber;
                    wallet.Color = updateEntity.Color;
                    wallet.ModifyDateTime = DateTime.UtcNow;
                    wallet.DeleteDateTime = null;
                    break;

                case "delete":
                    var toDelete = await _context.Wallets
                        .FirstOrDefaultAsync(w => w.Id == operation.ResourceId && w.UserId == userId);

                    if (toDelete == null)
                        return;

                    toDelete.DeleteDateTime = DateTime.UtcNow;
                    toDelete.ModifyDateTime = DateTime.UtcNow;
                    break;

                default:
                    throw new ArgumentException($"Unsupported operation_type '{operationType}' for wallet");
            }
        }

        private async Task HandleGoalOperationAsync(int userId, string operationType, SyncOperationRequest operation)
        {
            switch (operationType)
            {
                case "create":
                    var createEntity = DeserializeResource<Goal>(operation);
                    createEntity.Id = 0;
                    createEntity.UserId = userId;
                    createEntity.CreateDateTime = DateTime.UtcNow;
                    createEntity.ModifyDateTime = DateTime.UtcNow;
                    createEntity.DeleteDateTime = null;
                    createEntity.IsActive = true;
                    _context.Goals.Add(createEntity);
                    break;

                case "update":
                    var goal = await _context.Goals
                        .FirstOrDefaultAsync(g => g.Id == operation.ResourceId && g.UserId == userId);

                    if (goal == null)
                        throw new KeyNotFoundException($"Goal {operation.ResourceId} not found");

                    var updateEntity = DeserializeResource<Goal>(operation);
                    goal.Title = updateEntity.Title;
                    goal.GoalAmount = updateEntity.GoalAmount;
                    goal.CurrentAmount = updateEntity.CurrentAmount;
                    goal.Currency = updateEntity.Currency;
                    goal.Description = updateEntity.Description;
                    goal.Deadline = updateEntity.Deadline;
                    goal.ImageUrl = updateEntity.ImageUrl;
                    goal.ModifyDateTime = DateTime.UtcNow;
                    goal.DeleteDateTime = null;
                    goal.IsActive = true;
                    break;

                case "delete":
                    var toDelete = await _context.Goals
                        .FirstOrDefaultAsync(g => g.Id == operation.ResourceId && g.UserId == userId);

                    if (toDelete == null)
                        return;

                    toDelete.IsActive = false;
                    toDelete.DeleteDateTime = DateTime.UtcNow;
                    toDelete.ModifyDateTime = DateTime.UtcNow;
                    break;

                default:
                    throw new ArgumentException($"Unsupported operation_type '{operationType}' for goal");
            }
        }

        private async Task HandleCategoryOperationAsync(int userId, string operationType, SyncOperationRequest operation)
        {
            switch (operationType)
            {
                case "create":
                    var createEntity = DeserializeResource<Category>(operation);
                    createEntity.Id = 0;
                    createEntity.UserId = userId;
                    createEntity.CreateDateTime = DateTime.UtcNow;
                    createEntity.ModifyDateTime = DateTime.UtcNow;
                    createEntity.DeleteDateTime = null;
                    createEntity.IsActive = true;
                    _context.Categories.Add(createEntity);
                    break;

                case "update":
                    var category = await _context.Categories
                        .FirstOrDefaultAsync(c => c.Id == operation.ResourceId && c.UserId == userId);

                    if (category == null)
                        throw new KeyNotFoundException($"Category {operation.ResourceId} not found");

                    var updateEntity = DeserializeResource<Category>(operation);
                    category.Name = updateEntity.Name;
                    category.Color = updateEntity.Color;
                    category.Icon = updateEntity.Icon;
                    category.Type = updateEntity.Type;
                    category.ModifyDateTime = DateTime.UtcNow;
                    category.DeleteDateTime = null;
                    category.IsActive = true;
                    break;

                case "delete":
                    var toDelete = await _context.Categories
                        .FirstOrDefaultAsync(c => c.Id == operation.ResourceId && c.UserId == userId);

                    if (toDelete == null)
                        return;

                    toDelete.IsActive = false;
                    toDelete.DeleteDateTime = DateTime.UtcNow;
                    toDelete.ModifyDateTime = DateTime.UtcNow;
                    break;

                default:
                    throw new ArgumentException($"Unsupported operation_type '{operationType}' for category");
            }
        }

        private static T DeserializeResource<T>(SyncOperationRequest operation)
        {
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            // Preferred format: "resource": { ... }
            if (operation.Resource.HasValue && operation.Resource.Value.ValueKind != JsonValueKind.Null)
            {
                try
                {
                    var resourcePayload = operation.Resource.Value.Deserialize<T>(options);
                    if (resourcePayload != null)
                        return resourcePayload;
                }
                catch (JsonException ex)
                {
                    throw new ArgumentException($"Failed to deserialize 'resource' for {operation.ResourceType}:{operation.OperationType}. Error: {ex.Message}");
                }
            }

            // Backward-compatible format: "payload": "{...json string...}"
            if (!string.IsNullOrWhiteSpace(operation.Payload))
            {
                try
                {
                    // Try to deserialize the payload string directly
                    var payloadObject = JsonSerializer.Deserialize<T>(operation.Payload, options);
                    if (payloadObject != null)
                        return payloadObject;
                }
                catch (JsonException)
                {
                    // Try to unescape and deserialize
                    try
                    {
                        var unescaped = System.Text.RegularExpressions.Regex.Unescape(operation.Payload);
                        var doubleDecoded = JsonSerializer.Deserialize<T>(unescaped, options);
                        if (doubleDecoded != null)
                            return doubleDecoded;
                    }
                    catch (JsonException)
                    {
                        // Fall through to manual parsing
                    }
                }
            }

            throw new ArgumentException(
                $"Missing or invalid resource data for {operation.ResourceType}:{operation.OperationType}. " +
                $"Provide either 'resource' object or 'payload' JSON string. Raw payload: {(operation.Payload?.Length > 200 ? operation.Payload?.Substring(0, 200) + "..." : operation.Payload)}");
        }


        private static TransactionResponse MapTransaction(Transaction transaction)
        {
            return new TransactionResponse
            {
                Id = transaction.Id,
                Name = transaction.Name,
                Amount = transaction.Amount,
                Note = transaction.Note,
                Type = transaction.Type,
                TransactionDate = transaction.TransactionDate,
                WalletId = transaction.WalletId,
                CategoryId = transaction.CategoryId,
                UserId = transaction.UserId,
                CreatedAt = transaction.CreateDateTime,
                Tags = transaction.Tags.Select(t => t.Name).ToList()
            };
        }

        private async Task<WalletResponse> MapWalletAsync(Wallet wallet, int viewerUserId)
        {
            var myRole = await _walletPermissions.GetMyRoleStringAsync(viewerUserId, wallet.Id);
            return new WalletResponse
            {
                Id = wallet.Id,
                Name = wallet.Name,
                Currency = wallet.Currency,
                Balance = wallet.Balance,
                WalletType = wallet.WalletTypeString,
                CardNumber = wallet.CardNumber,
                Color = wallet.Color,
                UserId = wallet.UserId,
                OwnerUserId = wallet.UserId,
                IsShared = wallet.UserId != viewerUserId,
                MyRole = myRole,
                CreatedAt = wallet.CreateDateTime
            };
        }

        private static WalletMemberSyncResponse MapWalletMember(WalletMember m) => new()
        {
            Id = m.Id,
            WalletId = m.WalletId,
            UserId = m.UserId,
            Role = m.Role,
            JoinedAt = m.JoinedAt,
            IsActive = m.IsActive,
            ModifyDateTime = m.ModifyDateTime
        };

        private static GoalResponse MapGoal(Goal goal)
        {
            return new GoalResponse
            {
                Id = goal.Id,
                Title = goal.Title,
                GoalAmount = goal.GoalAmount,
                CurrentAmount = goal.CurrentAmount,
                Currency = goal.Currency,
                Description = goal.Description,
                Deadline = goal.Deadline,
                ImageUrl = goal.ImageUrl,
                UserId = goal.UserId,
                CreatedAt = goal.CreateDateTime
            };
        }

        private static CategoryResponse MapCategory(Category category)
        {
            return new CategoryResponse
            {
                Id = category.Id,
                Name = category.Name,
                Type = category.Type,
                Color = category.Color,
                Icon = category.Icon,
                UserId = category.UserId
            };
        }

        private static TagResponse MapTag(Tag tag) => new TagResponse
        {
            Id = tag.Id,
            Name = tag.Name,
            UserId = tag.UserId
        };

        /// <summary>
        /// UTC calendar month/year for savings recalculation, aligned with MonthlySavingsGoal month boundaries.
        /// </summary>
        private static void AddSavingsAffectedMonth(HashSet<(int Year, int Month)> set, DateTime transactionDate)
        {
            var utc = transactionDate.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(transactionDate, DateTimeKind.Utc)
                : transactionDate.ToUniversalTime();
            set.Add((utc.Year, utc.Month));
        }
    }
}
