using System;
using NUnit.Framework;

namespace Juahn.V2.Services.Tests
{
    public sealed class ServiceContainerBindingTests
    {
        private interface IFirst { }
        private interface ISecond { }
        private interface IThird { }
        private class Service : IFirst, ISecond, IThird { }

        [Test]
        public void FailureOnSecondKeyPreservesPriorInstance()
        {
            var container = new ServiceContainer();
            var prior = new Service();
            container.Bind<ISecond>(prior);
            Assert.Throws<ArgumentException>(() => container.Bind<IFirst, ISecond>(new Service()));
            Assert.That(container.TryResolve<IFirst>(out _), Is.False);
            Assert.That(container.Resolve<ISecond>(), Is.SameAs(prior));
        }

        [Test]
        public void FailureOnThirdKeyLeavesOriginalFactoryLazy()
        {
            var container = new ServiceContainer();
            int calls = 0;
            container.BindFactory<IThird>(() => { calls++; return new Service(); });
            Assert.Throws<ArgumentException>(() => container.Bind<IFirst, ISecond, IThird>(new Service()));
            Assert.That(container.TryResolve<IFirst>(out _), Is.False);
            Assert.That(container.TryResolve<ISecond>(out _), Is.False);
            Assert.That(calls, Is.Zero);
            Assert.That(container.Resolve<IThird>(), Is.SameAs(container.Resolve<IThird>()));
            Assert.That(calls, Is.EqualTo(1));
        }

        [Test]
        public void DuplicateOrConcreteKeysLeaveAllKeysAvailableForRetry()
        {
            var container = new ServiceContainer();
            var service = new Service();
            Assert.Throws<ArgumentException>(() => container.Bind<IFirst, ISecond, IFirst>(service));
            Assert.Throws<ArgumentException>(() => container.Bind<IFirst, Service>(service));
            container.Bind<IFirst, ISecond, IThird>(service);
            Assert.That(container.Resolve<IFirst>(), Is.SameAs(service));
            Assert.That(container.Resolve<ISecond>(), Is.SameAs(service));
            Assert.That(container.Resolve<IThird>(), Is.SameAs(service));
        }
    }
}
