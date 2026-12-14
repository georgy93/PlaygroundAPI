namespace Playground.Application.Interfaces;

using Domain.ValueObjects;

public interface IIdGenerator
{
    SnowflakeId NewId();
}