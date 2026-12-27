# Примеры Filin Event Sourcing и Dynamic Consistency Boundaries (DCB)

[English](../../en/examples/README.md) | [Русский](README.md)

В репозитории собраны реализации примеров **Dynamic Consistency Boundaries (DCB)** со страницы [dcb.events/examples/](https://dcb.events/examples/), построенные на библиотеке **Filin** для .NET.

---

## 🎯 Обзор архитектуры

Традиционный Event Sourcing и DDD часто заставляют выбирать между двумя крайностями:

1. **Монолитные aggregate roots**: объединение нескольких сущностей в один большой поток создаёт конкуренцию за блокировки и узкие места по пропускной способности.
2. **Eventual consistency и саги**: независимые потоки с асинхронными обработчиками порождают гонки, сложную компенсацию и плохой пользовательский опыт.

### Решение Filin

**Filin** избавляется от статических границ агрегатов, строя границы согласованности динамически во время выполнения команды. Команды и события объявляют доменные теги (например, `bike:{id}`, `member:{id}`, `username:{handle}`), и Filin собирает временную строго согласованную границу вокруг затронутых сущностей.

```text
       [Command] ---> Declares Event Tags ([EventTag])
                           │
                           ▼
          [Filin Dynamic Boundary Construction]
          (Loads events matching tagged streams)
                           │
                           ▼
             [Lightweight Decision State]
                           │
                           ▼
                     [Decider.Decide]
              (Pure, deterministic validation)
                           │
                           ▼
                    [Emit DCB Events]
```

---

## 📚 Каталог примеров

### 1. 🚲 [Аренда велосипедов](BikeRental.md)

* **Задача**: жизненный цикл велосипеда (`Available` → `Rented` → `InRepair`), не более **2 активных аренд** у участника, проверка владельца при возврате, атомарный возврат повреждённого велосипеда.
* **Решение DCB**: команды объявляют теги `bike:{bikeId}` и `member:{memberId}`; `RentBikeDecider` проверяет доступность и лимит в лёгком состоянии без блокировки остальных.
* **Основные эндпоинты**: `POST /bike-rental/bikes`, `POST /bike-rental/bikes/{bikeId}/rent`, `POST /bike-rental/bikes/{bikeId}/return`
* **Документация**: [`BikeRental.md`](BikeRental.md)

---

### 2. 🎓 [Подписки на курсы (Edu)](Edu.md)

* **Задача**: вместимость курса ($N$, по умолчанию 25), не более **10 активных курсов** у студента, запрет повторной записи, глобальная уникальность названий курсов.
* **Решение DCB**: границы `course:{courseId}` + `student:{studentId}` для подписок и отдельный тег `course_name:{name}` для создания и переименования курсов.
* **Основные эндпоинты**: `POST /edu/courses`, `POST /edu/courses/{courseId}/students`, `POST /edu/students`
* **Документация**: [`Edu.md`](Edu.md)

---

### 3. 🏷️ [Динамическая цена товара](DynamicProductPrice.md)

* **Задача**: проверка цены, показанной при оформлении заказа, поддержка корзины из нескольких товаров, частые изменения цен и **10-минутный льготный период** для прежней цены.
* **Решение DCB**: `OrderProducts` динамически формирует теги всех товаров корзины (`product:{id1}`, `product:{id2}`...), а временные правила проверяются в `ProductPriceState`.
* **Основные эндпоинты**: `GET /dynamic-product-price/products`, `PUT /dynamic-product-price/products/{productId}/price`, `POST /dynamic-product-price/orders`
* **Документация**: [`DynamicProductPrice.md`](DynamicProductPrice.md)

---

### 4. 🔢 [Номер счёта](InvoiceNumber.md)

* **Задача**: выдавать уникальные номера счетов, образующие **непрерывную последовательность** (1, 2, 3...) по серии, без глобальных блокировок и пропусков при откате транзакций.
* **Решение DCB**: события группируются по `series:{seriesId}` и `invoice:{invoiceId}`; проектор определяет следующий номер ($N + 1$), независимые серии работают параллельно.
* **Основные эндпоинты**: `POST /invoicing/invoices`, `GET /invoicing/invoices/{invoiceId}`
* **Документация**: [`InvoiceNumber.md`](InvoiceNumber.md)

---

### 5. 📚 [Библиотечные выдачи](LibraryLoans.md)

* **Задача**: лимит **3 активных выдачи** и **2 продления**, проверка блокировки участника и резерваций книги, а также **цепочка чтений** при сканировании штрихкода (`CopyId` → `BorrowerId` + `BookId`).
* **Решение DCB**: составной проектор `RenewLoanStateProjector` объединяет три независимые стадии: стадия 1 читает состояние выдачи экземпляра по `copy:{id}`, стадия 2 выводит `member:{borrowerId}` из `CopyLoanState.BorrowerId`, стадия 3 выводит `book:{bookId}` из `CopyLoanState.BookId`. Команда объявляет только тег экземпляра; `StateManager` загружает стадии до неподвижной точки, а `CommandHandler` записывает события с объединением всех запросов стадий и checkpoint первого чтения в `After`.
* **Основные эндпоинты**: `POST /library-loans/copies`, `PUT /library-loans/copies/{copyId}/loan`, `PATCH /library-loans/copies/{copyId}/loan`, `PUT /library-loans/books/{bookId}/reservations/{memberId}`
* **Документация**: [`LibraryLoans.md`](LibraryLoans.md)

---

### 6. 🔑 [Opt-In токен](OptInToken.md)

* **Задача**: двойное подтверждение email и passwordless-аутентификация с помощью одноразовых кодов; строгая **одноразовость** и **истечение срока** без Redis и фоновых задач очистки.
* **Решение DCB**: узкая граница `emailAddress:{email}` + `otp:{otp}`; после подтверждения `OptInState.IsUsed` блокирует повторные попытки.
* **Основные эндпоинты**: `POST /opt-in-token/sign-ups`, `POST /opt-in-token/sign-ups/confirm`
* **Документация**: [`OptInToken.md`](OptInToken.md)

---

### 7. 🛡️ [Защита от дублирования записей](PreventRecordDuplication.md)

* **Задача**: **идемпотентность** запросов при повторных отправках, сетевых retry и перезапусках обработчиков без раскрытия внутренних UUID и без вспомогательных хранилищ токенов.
* **Решение DCB**: тег `idempotencyToken:{token}` для команд и детерминированные токены реакций `reaction:{handler}:{sequencePosition}` для фоновых обработчиков.
* **Основные эндпоинты**: `POST /prevent-record-duplication/orders`, `GET /prevent-record-duplication/orders/{orderId}`
* **Документация**: [`PreventRecordDuplication.md`](PreventRecordDuplication.md)

---

### 8. ⭐ [Отзывы о товарах](ProductReviews.md)

* **Задача**: один отзыв на пару покупатель-товар, проверка подтверждённой покупки и запрет отзывов для снятых с продажи товаров.
* **Решение DCB**: события заказов, отзывов и снятия с продажи связываются тегами `product:{id}` и `customer:{id}` в одну границу без искусственных агрегатов.
* **Основные эндпоинты**: `POST /product-reviews/orders`, `POST /product-reviews/products/{productId}/reviews`, `DELETE /product-reviews/products/{productId}`
* **Документация**: [`ProductReviews.md`](ProductReviews.md)

---

### 9. 👤 [Уникальное имя пользователя](UniqueUsername.md)

* **Задача**: глобальная уникальность ника, смена и закрытие аккаунта с освобождением старого ника и **3-дневным удержанием**.
* **Решение DCB**: граница ограничена `username:{handle}`; `ChangeUsername` отображает `new-username:{handle}` на `username:{handle}` через `[QueryTagParameters(..., From = "new-username")]`, deciders проверяют доступность и удержание детерминированно.
* **Основные эндпоинты**: `POST /unique-username/accounts`, `GET /unique-username/accounts/{username}`, `PATCH /unique-username/accounts/{username}`, `DELETE /unique-username/accounts/{username}`
* **Документация**: [`UniqueUsername.md`](UniqueUsername.md)

---

## 📊 Сравнительная таблица

| Пример | Основные сущности | Теги событий | Ключевой инвариант |
| :--- | :--- | :--- | :--- |
| **Bike Rental** | Bike, Member | `bike:{id}`, `member:{id}` | Не более 2 аренд, доступность, владелец возврата |
| **Course Subscriptions** | Course, Student | `course:{id}`, `student:{id}`, `course_name:{name}` | Вместимость, не более 10 курсов, уникальность названий |
| **Dynamic Product Price** | Product, Order, Cart | `order:{id}`, `product:{id}` | Цена при заказе, льготный период 10 минут, мультитоварная корзина |
| **Invoice Number** | Invoice, Series | `invoice:{id}`, `series:{id}` | Непрерывная последовательность ($N+1$) по серии |
| **Library Loans** | Copy, Book, Member | `copy:{id}` и выведенные `member:{id}`, `book:{id}` | Лимит 3, 2 продления, блокировки и резервации через цепочку чтений |
| **Opt-In Token** | Email, OTP Code | `emailAddress:{email}`, `otp:{otp}` | Одноразовый код, срок действия, без Redis |
| **Prevent Record Duplication** | Command, Idempotency Token | `idempotencyToken:{token}` | Идемпотентность команд и реакций |
| **Product Reviews** | Product, Customer, Order | `product:{id}`, `customer:{id}` | Один отзыв на пару, подтверждённая покупка, снятие с продажи |
| **Unique Username** | Username | `username:{handle}` | Глобальная уникальность и удержание 3 дня |

---

## 🛠️ Основные строительные блоки

1. **Декларативные теги (`[EventTag]`)**: команды и события объявляют доменные теги, по которым Filin строит границы.
2. **Чистые deciders (`IDecider<TCommand, TState>`)**: бизнес-правила в виде чистых функций, возвращающих `DecideResult` (события или доменные ошибки).
3. **Лёгкие проекторы (`IProjector<TState>`)**: строят состояние только по событиям, соответствующим динамической границе.
4. **Составные проекторы (`IChainedProjector<TState>`)**: `[ChainedProjector]`, `[ChainStage]` и `[ChainStageTag]` объединяют независимые проекторы стадий в составное состояние решения, выводят теги последующих запросов из состояния более ранних стадий и записывают события с объединением накопленных запросов и checkpoint первого чтения. См. [Цепочки чтений](../chained-reads.md) и пример [Library Loans](LibraryLoans.md).
5. **In-memory проекторы (`InMemoryOnly = true`)**: в примерах одноразовые или крошечные проекции (например, OTP/idempotency-состояние или view одного события) помечаются `[Projector(..., InMemoryOnly = true)]`, когда переиграть несколько небольших событий из журнала дешевле, чем загружать и сохранять проекцию в `IProjectionStore`. Более крупные и долгоживущие проекции остаются персистентными, а `Playground.Web` по-прежнему подключает `AddProjectionStoreAdoNet()`. Дескрипторы цепочек всегда существуют только в памяти и никогда не сохраняют составное состояние и состояния стадий.
6. **Принцип FailFast**: проекторы выбрасывают `UnexpectedEventTypeException` при неожиданном событии, предотвращая тихую порчу состояния. Это пользовательское исключение из playground, унаследованное от `ProjectorException`; в своём приложении определите аналогичное.
7. **Интеграция с RFC 7807 ProblemDetails**: `DomainErrors` отображаются в HTTP `422 Unprocessable Entity`.

Полная реализация и запуск примеров описаны в [Playground](../../../playground/Playground.Web/README.md).
