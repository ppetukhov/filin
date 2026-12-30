# Course Subscriptions

[English](../../en/examples/CourseSubscriptions.md) | [Русский](CourseSubscriptions.md)

По мотивам [dcb.events/examples/course-subscriptions](https://dcb.events/examples/course-subscriptions/). Пример: [`samples/CourseSubscriptions`](../../../samples/CourseSubscriptions/README.md).

## Задача

- Курс принимает не больше студентов, чем его текущая вместимость.
- Вместимость можно изменить на любое значение, отличное от текущего.
- Студент может быть подписан не более чем на пять курсов.
- Нельзя подписать студента на один и тот же курс дважды.

## Модель DCB

События: `CourseDefined`, `CourseCapacityChanged`, `StudentSubscribedToCourse`.

Команды: `DefineCourse`, `ChangeCourseCapacity`, `SubscribeStudentToCourse`.

Проекции:

- `CourseExists(course)`;
- `CourseCapacity(course)`;
- `CourseSubscriptionCount(course)`;
- `StudentSubscriptionCount(student)`;
- `StudentAlreadySubscribed(student, course)`.

`SubscribeStudentToCourse` объединяет теги `course` и `student`: команда читает вместимость и число подписок курса вместе с подписками студента в одной границе согласованности.

## Реализация на Filin

`CourseStateProjector` обслуживает создание курса и изменение вместимости. `SubscribeCourseStateProjector` собирает элементы запроса `course` и `student` в словари по идентификаторам; decider проверяет существование курса, вместимость, дубликат подписки и лимит в пять курсов.

## Сценарии

Тесты покрывают создание курса, изменение вместимости, подписку при наличии мест, подписку на несуществующий или заполненный курс, повторную подписку и превышение лимита в пять курсов.

Запуск:

```bash
dotnet test samples/CourseSubscriptions/CourseSubscriptions.slnx -c Release
```
