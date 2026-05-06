using DAL.Data;
using DTO.Goal;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BLL.Services
{
    public class GoalService : IGoalService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<GoalService> _logger;

        public GoalService(
            ApplicationDbContext context,
            ILogger<GoalService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<List<GoalResponse>> GetUserGoalsAsync(int userId)
        {
            _logger.LogInformation($"Getting all goals for user {userId}");

            var goals = await _context.Goals
                .Where(g => g.UserId == userId && g.IsActive)
                .OrderByDescending(g => g.CreateDateTime)
                .ToListAsync();

            return goals.Select(MapToGoalResponse).ToList();
        }

        public async Task<GoalResponse> GetGoalAsync(int userId, int goalId)
        {
            var goal = await _context.Goals
                .FirstOrDefaultAsync(g => g.Id == goalId && g.UserId == userId && g.IsActive);

            if (goal == null)
                throw new KeyNotFoundException("Goal not found or you don't have permission");

            return MapToGoalResponse(goal);
        }

        public async Task<GoalResponse> CreateGoalAsync(int userId, GoalCreate request)
        {
            _logger.LogInformation($"Creating goal. UserId: {userId}, Title: {request.Title}, GoalAmount: {request.GoalAmount}");

            if (request.GoalAmount <= 0)
                throw new ArgumentException("Goal amount must be greater than zero");

            var now = DateTime.UtcNow;

            var goal = new Goal
            {
                Title = request.Title,
                GoalAmount = request.GoalAmount,
                CurrentAmount = 0.00m,
                Currency = request.Currency,
                Description = request.Description,
                Deadline = request.Deadline,
                UserId = userId,
                CreateDateTime = now,
                ModifyDateTime = now,
                IsActive = true
            };

            _context.Goals.Add(goal);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"Goal created successfully. GoalId: {goal.Id}");
            return MapToGoalResponse(goal);
        }

        public async Task<GoalResponse> UpdateGoalAsync(int userId, int goalId, GoalUpdate request)
        {
            var goal = await _context.Goals
                .FirstOrDefaultAsync(g => g.Id == goalId && g.UserId == userId && g.IsActive);

            if (goal == null)
                throw new KeyNotFoundException("Goal not found or you don't have permission");

            // Update only provided fields
            if (request.Title != null)
                goal.Title = request.Title;

            if (request.GoalAmount.HasValue)
            {
                if (request.GoalAmount.Value <= 0)
                    throw new ArgumentException("Goal amount must be greater than zero");
                goal.GoalAmount = request.GoalAmount.Value;
            }

            if (request.CurrentAmount.HasValue)
            {
                if (request.CurrentAmount.Value < 0)
                    throw new ArgumentException("Current amount cannot be negative");
                goal.CurrentAmount = request.CurrentAmount.Value;
            }

            if (request.Currency != null)
                goal.Currency = request.Currency;

            if (request.Description != null)
                goal.Description = request.Description;

            if (request.Deadline.HasValue)
                goal.Deadline = request.Deadline;

            goal.ModifyDateTime = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return MapToGoalResponse(goal);
        }

        public async Task DeleteGoalAsync(int userId, int goalId)
        {
            var goal = await _context.Goals
                .FirstOrDefaultAsync(g => g.Id == goalId && g.UserId == userId && g.IsActive);

            if (goal == null)
                throw new KeyNotFoundException("Goal not found or you don't have permission");

            // Soft delete
            goal.IsActive = false;
            goal.DeleteDateTime = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            _logger.LogInformation($"Goal deleted successfully. GoalId: {goalId}");
        }

        private GoalResponse MapToGoalResponse(Goal goal)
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
    }
}
