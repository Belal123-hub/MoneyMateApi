using DTO.Goal;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace BLL.Services
{
    public interface IGoalService
    {
        Task<List<GoalResponse>> GetUserGoalsAsync(int userId);
        Task<GoalResponse> GetGoalAsync(int userId, int goalId);
        Task<GoalResponse> CreateGoalAsync(int userId, GoalCreate request);
        Task<GoalResponse> UpdateGoalAsync(int userId, int goalId, GoalUpdate request);
        Task DeleteGoalAsync(int userId, int goalId);
    }
}
