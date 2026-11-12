# Extensions

- `HarmonyExtensions` (`GetFieldValue`, `SetFieldValue`, `CallMethod`, …) never throw on a wrong name: reads and calls return the type's default, writes do nothing. `CallMethod` matches overloads by the arguments' runtime types, a null counting as `object`.
- A value set through `FindFieldWithPath`'s result on a path through a struct lands on a copy; `DynamicFieldsValueSetter` stores changed structs back.
