namespace Playground.Persistence.EntityFramework.ValueConverters;

using Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

internal sealed class SnowflakeIdConverter() : ValueConverter<SnowflakeId, long>(id => id.Value, value => new SnowflakeId(value));