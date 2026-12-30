# Bike Rental

[English](../../en/examples/BikeRental.md) | [Русский](BikeRental.md)

По мотивам [dcb.events/examples/bike-rental](https://dcb.events/examples/bike-rental/). Пример: [`samples/BikeRental`](../../../samples/BikeRental/README.md).

## Задача

- Велосипед можно арендовать только в статусе `Available`, но не `Rented` или `InRepair`.
- Участник может одновременно арендовать не более двух велосипедов и возвращать только свои.
- Возвращённый с повреждением велосипед сразу отправляется в ремонт в рамках того же решения.

## Модель DCB

События: `BikeAddedToFleet`, `BikeRented`, `BikeReturned`, `BikeSentToRepair`, `BikeRepaired`.

Команды: `AddBikeToFleet`, `SendBikeToRepair`, `RepairBike`, `RentBike`, `ReturnBike`.

Проекции:

- `status` велосипеда: `Unknown` → `Available` → `Rented` / `InRepair`;
- `activeRentals` участника: увеличивается на `BikeRented`, уменьшается на `BikeReturned`;
- `BikeRentedByMember(bike, member)` для проверки владельца при возврате.

`RentBike` и `ReturnBike` несут теги `bike` и `member`, поэтому конкурентные аренды одним участником или одного велосипеда попадают в одну границу согласованности.

## Реализация на Filin

`BikeStatus` — перечисление. `BikeStateProjector` обслуживает команды жизненного цикла велосипеда; `RentalStateProjector` проецирует события велосипедов и аренды участников в словари по идентификаторам, поэтому decider ищет только сущности из команды. Повреждённый возврат возвращает два события, которые добавляются атомарно.

## Сценарии

Тесты покрывают аренду доступного, занятого, отремонтированного велосипеда, аренду третьего велосипеда, отправку арендованного велосипеда в ремонт, возврат своего, чужого и повреждённого велосипеда, а также повторную аренду после возврата.

Запуск:

```bash
dotnet test samples/BikeRental/BikeRental.slnx -c Release
```
