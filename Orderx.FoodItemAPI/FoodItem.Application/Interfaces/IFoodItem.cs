using SharedLibrary.Interfaces;
using DomainFoodItem = FoodItem.Domain.Entities.FoodItem;

namespace FoodItem.Application.Interfaces
{
    public interface IFoodItem : IGenericInterface<DomainFoodItem>
    {
    }
}
