# ADR 004: Kişiselleştirme Stüdyosu ve Dinamik Fiyatlama (Strategy Pattern)

## Durum
Kabul Edildi (Faz 3)

## Karar
- Ürün kişiselleştirme ek ücretleri (`Engraving`, `Material`, `GiftWrap`) if-else blokları yerine `ICustomizationPricingStrategy` arayüzü ve `PricingEngine` ile uygulandı (SOLID Open/Closed Principle).
- Yeni bir özelleştirme tipi eklendiğinde mevcut `OrderService` kodu değişmeden yalnızca yeni strateji sınıfı DI konteynerine kaydedilir.
