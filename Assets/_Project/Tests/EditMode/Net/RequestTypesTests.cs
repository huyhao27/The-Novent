using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Net
{
    /// <summary>Every request must survive the trip to the host as JsonUtility text (IRequestChannel).</summary>
    public class RequestTypesTests
    {
        private static Type[] Requests()
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                .Where(assembly => assembly.GetName().Name is "Novent.Gameplay.Shared" or "Novent.DevTools")
                .SelectMany(assembly => assembly.GetTypes())
                .Where(type => type.IsValueType && type.Name.EndsWith("Request", StringComparison.Ordinal))
                .ToArray();
        }

        [Test]
        public void EveryRequest_AsJson_CarriesAllItsFields()
        {
            var types = Requests();
            Assert.That(types.Length, Is.GreaterThan(30));

            foreach (var type in types)
            {
                var json = JsonUtility.ToJson(Activator.CreateInstance(type));
                Assert.That(type.GetProperties(BindingFlags.Public | BindingFlags.Instance), Is.Empty, type.Name);
                foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
                {
                    Assert.That(json, Does.Contain($"\"{field.Name}\":"), type.Name);
                }
            }
        }
    }
}
