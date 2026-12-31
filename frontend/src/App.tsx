import { useEffect, useRef, useState } from 'react'

const API_URL = import.meta.env.VITE_API_URL || 'http://localhost:5100'
const resolveImg = (url: string) => (url?.startsWith('/uploads/') ? `${API_URL}${url}` : url)

async function optimizeImageToWebP(file: File, maxSize = 1000, quality = 0.8): Promise<Blob> {
  return new Promise((resolve, reject) => {
    const img = new Image()
    const objectUrl = URL.createObjectURL(file)
    img.onload = () => {
      URL.revokeObjectURL(objectUrl)
      let { width, height } = img
      if (width > maxSize || height > maxSize) {
        if (width >= height) {
          height = Math.round((height * maxSize) / width)
          width = maxSize
        } else {
          width = Math.round((width * maxSize) / height)
          height = maxSize
        }
      }
      const canvas = document.createElement('canvas')
      canvas.width = width
      canvas.height = height
      const ctx = canvas.getContext('2d')
      if (!ctx) return reject(new Error('Canvas desteklenmiyor'))
      ctx.drawImage(img, 0, 0, width, height)
      canvas.toBlob(
        blob => (blob ? resolve(blob) : reject(new Error('Görsel dönüştürülemedi'))),
        'image/webp',
        quality
      )
    }
    img.onerror = () => {
      URL.revokeObjectURL(objectUrl)
      reject(new Error('Görsel okunamadı'))
    }
    img.src = objectUrl
  })
}

interface Product {
  id: string
  name: string
  description: string
  price: number
  stock: number
  isLimitedDrop: boolean
  imageUrl: string
  storeId: string
  storeName: string
  categoryName: string
  averageRating: number
  reviewCount: number
}

interface ProductReview {
  id: string
  userName: string
  rating: number
  comment: string
  createdAtUtc: string
}

interface Category {
  id: string
  name: string
  slug: string
}

interface AuthUser {
  token: string
  fullName: string
  email: string
  role: string
}

interface OrderItemDto {
  productId: string
  productName: string
  unitPrice: number
  quantity: number
}

interface VendorOrder {
  vendorOrderId: string
  storeName: string
  subTotal: number
  platformCommission: number
  sellerPayout: number
  status: string
  carrier: string
  trackingCode: string
  items: OrderItemDto[]
  returnReason?: string | null
}

interface OrderResult {
  orderId: string
  orderNumber: string
  totalAmount: number
  shippingAddress: string
  paymentMethod: string
  paymentStatus: string
  createdAtUtc: string
  vendorOrders: VendorOrder[]
}

interface SellerVendorOrder {
  vendorOrderId: string
  orderNumber: string
  customerName: string
  shippingAddress: string
  storeName: string
  subTotal: number
  sellerPayout: number
  status: string
  carrier: string
  trackingCode: string
  createdAtUtc: string
  items: OrderItemDto[]
  returnReason?: string | null
}

interface CartItem {
  key: string
  product: Product
  quantity: number
  customText?: string
  material?: string
  giftWrap?: boolean
  extraCost: number
}

const STATUS_STEPS = ['Paid', 'Preparing', 'Shipped', 'Delivered'] as const
const STATUS_LABELS: Record<string, string> = {
  Pending: 'Beklemede',
  Paid: 'Ödeme Onaylandı',
  Preparing: 'Hazırlanıyor',
  Shipped: 'Kargoda',
  Delivered: 'Teslim Edildi',
  Cancelled: 'İptal Edildi',
  ReturnRequested: 'İade Talep Edildi',
  Refunded: 'İade Edildi'
}

export default function App() {
  const [products, setProducts] = useState<Product[]>([])
  const [categories, setCategories] = useState<Category[]>([])
  const [cart, setCart] = useState<CartItem[]>([])
  const [user, setUser] = useState<AuthUser | null>(() => {
    const saved = localStorage.getItem('sc_auth_user')
    if (!saved) return null
    try { return JSON.parse(saved) } catch { localStorage.removeItem('sc_auth_user'); return null }
  })
  const [lastOrder, setLastOrder] = useState<OrderResult | null>(null)
  const [toast, setToast] = useState<string | null>(null)

  const [searchQuery, setSearchQuery] = useState('')
  const [selectedCategory, setSelectedCategory] = useState<string>('Tümü')
  const [sortBy, setSortBy] = useState<'featured' | 'price-asc' | 'price-desc' | 'stock'>('featured')
  const [cartOpen, setCartOpen] = useState(false)
  const carouselRef = useRef<HTMLDivElement>(null)

  const [authModal, setAuthModal] = useState<'login' | 'register' | null>(null)
  const [fullName, setFullName] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [role, setRole] = useState<'Customer' | 'Seller'>('Customer')

  const [checkoutOpen, setCheckoutOpen] = useState(false)
  const [shipCity, setShipCity] = useState('')
  const [shipAddress, setShipAddress] = useState('')
  const [cardHolder, setCardHolder] = useState('')
  const [cardNumber, setCardNumber] = useState('')
  const [cardExpiry, setCardExpiry] = useState('')
  const [cardCvv, setCardCvv] = useState('')
  const [isPaying, setIsPaying] = useState(false)

  const [ordersOpen, setOrdersOpen] = useState(false)
  const [myOrders, setMyOrders] = useState<OrderResult[]>([])
  const [sellerOrdersOpen, setSellerOrdersOpen] = useState(false)
  const [sellerOrders, setSellerOrders] = useState<SellerVendorOrder[]>([])

  // Return & Review states
  const [returnTargetId, setReturnTargetId] = useState<string | null>(null)
  const [returnReason, setReturnReason] = useState('')
  const [reviewTarget, setReviewTarget] = useState<{ productId: string; productName: string } | null>(null)
  const [reviewRating, setReviewRating] = useState(5)
  const [reviewComment, setReviewComment] = useState('')

  // Product Creation Modal & Image Upload
  const [showProductModal, setShowProductModal] = useState(false)
  const [prodName, setProdName] = useState('')
  const [prodDesc, setProdDesc] = useState('')
  const [prodPrice, setProdPrice] = useState('')
  const [prodStock, setProdStock] = useState('')
  const [prodImage, setProdImage] = useState('')
  const [prodCategoryId, setProdCategoryId] = useState('')
  const [prodIsDrop, setProdIsDrop] = useState(true)
  const [isUploadingImg, setIsUploadingImg] = useState(false)
  const [uploadInfo, setUploadInfo] = useState<string | null>(null)

  // Product Detail & Reviews
  const [studioProduct, setStudioProduct] = useState<Product | null>(null)
  const [studioReviews, setStudioReviews] = useState<ProductReview[]>([])
  const [customText, setCustomText] = useState('')
  const [customMaterial, setCustomMaterial] = useState('Standart')
  const [customGiftWrap, setCustomGiftWrap] = useState(false)

  const notify = (msg: string) => {
    setToast(msg)
    setTimeout(() => setToast(null), 3500)
  }

  const fetchProducts = async () => {
    const res = await fetch(`${API_URL}/api/products`)
    if (res.ok) setProducts(await res.json())
  }

  const fetchCategories = async () => {
    const res = await fetch(`${API_URL}/api/products/categories`)
    if (res.ok) {
      const data: Category[] = await res.json()
      setCategories(data)
      if (data.length > 0 && !prodCategoryId) setProdCategoryId(data[0].id)
    }
  }

  const fetchMyOrders = async () => {
    if (!user) return
    const res = await fetch(`${API_URL}/api/orders/my`, {
      headers: { Authorization: `Bearer ${user.token}` }
    })
    if (res.ok) setMyOrders(await res.json())
  }

  const fetchSellerOrders = async () => {
    if (!user) return
    const res = await fetch(`${API_URL}/api/orders/seller`, {
      headers: { Authorization: `Bearer ${user.token}` }
    })
    if (res.ok) setSellerOrders(await res.json())
  }

  useEffect(() => {
    fetchProducts()
    fetchCategories()
  }, [])

  const saveUser = (authData: AuthUser | null) => {
    setUser(authData)
    if (authData) {
      localStorage.setItem('sc_auth_user', JSON.stringify(authData))
    } else {
      localStorage.removeItem('sc_auth_user')
      setLastOrder(null)
      setMyOrders([])
      setSellerOrders([])
      setOrdersOpen(false)
      setSellerOrdersOpen(false)
    }
  }

  const scrollCarousel = (dir: number) => {
    if (!carouselRef.current) return
    carouselRef.current.scrollBy({ left: dir * 310, behavior: 'smooth' })
  }

  const handleAuthSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    const endpoint = authModal === 'login' ? '/api/auth/login' : '/api/auth/register'
    const payload = authModal === 'login' ? { email, password } : { fullName, email, password, role }

    const res = await fetch(`${API_URL}${endpoint}`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload)
    })

    if (res.ok) {
      const data: AuthUser = await res.json()
      saveUser(data)
      setAuthModal(null)
      setFullName('')
      setEmail('')
      setPassword('')
      notify(`Hoş geldin, ${data.fullName}`)
    } else if (res.status === 429) {
      notify('Çok fazla deneme yaptınız. Lütfen 1 dakika bekleyin.')
    } else {
      const err = await res.json().catch(() => ({}))
      notify(err.message || err.detail || 'Giriş/Kayıt başarısız.')
    }
  }

  const handleImageFileChange = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0]
    if (!file || !user) return
    setIsUploadingImg(true)
    setUploadInfo(null)
    try {
      const originalKb = Math.round(file.size / 1024)
      const optimizedBlob = await optimizeImageToWebP(file, 1000, 0.8)
      const optimizedKb = Math.round(optimizedBlob.size / 1024)

      const formData = new FormData()
      formData.append('file', optimizedBlob, 'product.webp')

      const res = await fetch(`${API_URL}/api/products/upload-image`, {
        method: 'POST',
        headers: { Authorization: `Bearer ${user.token}` },
        body: formData
      })

      if (res.ok) {
        const data = await res.json()
        setProdImage(data.url)
        setUploadInfo(`Optimize edildi: ${originalKb} KB → ${optimizedKb} KB (WebP)`)
        notify('Görsel optimize edilip yüklendi!')
      } else {
        const err = await res.json().catch(() => ({}))
        notify(err.message || 'Görsel yüklenemedi.')
      }
    } catch {
      notify('Görsel işlenirken hata oluştu.')
    } finally {
      setIsUploadingImg(false)
    }
  }

  const handleCreateProduct = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!user) return

    const res = await fetch(`${API_URL}/api/products`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${user.token}` },
      body: JSON.stringify({
        name: prodName,
        description: prodDesc,
        price: Number(prodPrice),
        stock: Number(prodStock),
        isLimitedDrop: prodIsDrop,
        imageUrl: prodImage,
        categoryId: prodCategoryId
      })
    })

    if (res.ok) {
      setShowProductModal(false)
      setProdName(''); setProdDesc(''); setProdPrice(''); setProdStock(''); setProdImage(''); setUploadInfo(null)
      await fetchProducts()
      notify('Yeni ürün vitrine eklendi!')
    } else {
      const err = await res.json().catch(() => ({}))
      notify(err.detail || 'Ürün eklenirken hata oluştu.')
    }
  }

  const calcExtra = (text: string, mat: string, gift: boolean) =>
    (text.trim() ? 75 : 0) + (mat === 'Premium' ? 120 : mat === 'Özel Doku' ? 60 : 0) + (gift ? 45 : 0)

  const openStudio = async (p: Product) => {
    setStudioProduct(p)
    setCustomText('')
    setCustomMaterial('Standart')
    setCustomGiftWrap(false)
    setStudioReviews([])
    const res = await fetch(`${API_URL}/api/products/${p.id}/reviews`)
    if (res.ok) setStudioReviews(await res.json())
  }

  const addCustomizedToCart = () => {
    if (!studioProduct) return
    const extraCost = calcExtra(customText, customMaterial, customGiftWrap)
    const key = `${studioProduct.id}|${customText.trim()}|${customMaterial}|${customGiftWrap}`
    setCart(prev => {
      const existing = prev.find(i => i.key === key)
      if (existing) return prev.map(i => i.key === key ? { ...i, quantity: i.quantity + 1 } : i)
      return [...prev, {
        key,
        product: studioProduct,
        quantity: 1,
        customText: customText.trim() || undefined,
        material: customMaterial,
        giftWrap: customGiftWrap,
        extraCost
      }]
    })
    notify(`${studioProduct.name} sepete eklendi`)
    setStudioProduct(null)
    setCartOpen(true)
  }

  const addToCart = (product: Product) => {
    const key = `${product.id}||Standart|false`
    setCart(prev => {
      const existing = prev.find(i => i.key === key)
      if (existing) return prev.map(i => i.key === key ? { ...i, quantity: i.quantity + 1 } : i)
      return [...prev, { key, product, quantity: 1, extraCost: 0 }]
    })
    notify(`${product.name} sepete eklendi`)
  }

  const updateCartQty = (key: string, delta: number) => {
    setCart(prev => prev
      .map(i => i.key === key ? { ...i, quantity: i.quantity + delta } : i)
      .filter(i => i.quantity > 0)
    )
  }

  const openCheckout = () => {
    if (!user) {
      setCartOpen(false)
      setFullName(''); setEmail(''); setPassword('')
      setAuthModal('login')
      notify('Ödeme adımına geçmek için lütfen giriş yapın.')
      return
    }
    setCartOpen(false)
    setCardHolder(user.fullName)
    setCheckoutOpen(true)
  }

  const fillTestCard = () => {
    setShipCity('Örnek İl / Demo İlçe')
    setShipAddress('Demo Mahallesi, Örnek Sokak No: 1')
    setCardHolder(user?.fullName || 'Demo Müşteri')
    setCardNumber('4543 6012 3456 4242')
    setCardExpiry('12/29')
    setCardCvv('342')
  }

  const submitPaymentAndOrder = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!user) return
    const digits = cardNumber.replace(/\D/g, '')
    if (digits.length < 12) {
      notify('Lütfen geçerli bir kart numarası girin.')
      return
    }

    setIsPaying(true)
    try {
      const res = await fetch(`${API_URL}/api/orders`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${user.token}` },
        body: JSON.stringify({
          shippingAddress: `${shipAddress.trim()}, ${shipCity.trim()}`,
          paymentMethod: 'Kredi Kartı',
          cardLast4: digits.slice(-4),
          items: cart.map(c => ({
            productId: c.product.id,
            quantity: c.quantity,
            customText: c.customText,
            material: c.material,
            giftWrap: c.giftWrap
          }))
        })
      })
      if (res.ok) {
        const order: OrderResult = await res.json()
        setLastOrder(order)
        setCart([])
        setCheckoutOpen(false)
        await fetchProducts()
        notify(`Ödeme onaylandı! Sipariş No: ${order.orderNumber}`)
      } else {
        const err = await res.json().catch(() => ({}))
        notify(err.detail || err.message || 'Sipariş sırasında hata oluştu.')
      }
    } finally {
      setIsPaying(false)
    }
  }

  const updateVendorStatus = async (vendorOrderId: string, status: string, carrier: string, trackingCode: string) => {
    if (!user) return
    const res = await fetch(`${API_URL}/api/orders/vendor/${vendorOrderId}/status`, {
      method: 'PATCH',
      headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${user.token}` },
      body: JSON.stringify({ status, carrier, trackingCode })
    })
    if (res.ok) {
      notify(`Sipariş durumu güncellendi: ${STATUS_LABELS[status] || status}`)
      await fetchSellerOrders()
    } else {
      notify('Durum güncellenemedi.')
    }
  }

  const submitReturnRequest = async (vendorOrderId: string) => {
    if (!user || !returnReason.trim()) return
    const res = await fetch(`${API_URL}/api/orders/vendor/${vendorOrderId}/return`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${user.token}` },
      body: JSON.stringify({ reason: returnReason.trim() })
    })
    if (res.ok) {
      setReturnTargetId(null)
      setReturnReason('')
      await fetchMyOrders()
      notify('İade talebiniz satıcıya iletildi.')
    } else {
      const err = await res.json().catch(() => ({}))
      notify(err.message || 'İade talebi gönderilemedi.')
    }
  }

  const decideReturn = async (vendorOrderId: string, approve: boolean) => {
    if (!user) return
    const res = await fetch(`${API_URL}/api/orders/vendor/${vendorOrderId}/return-decision`, {
      method: 'PATCH',
      headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${user.token}` },
      body: JSON.stringify({ approve })
    })
    if (res.ok) {
      notify(approve ? 'İade onaylandı ve stok geri eklendi.' : 'İade talebi reddedildi.')
      await fetchSellerOrders()
      await fetchProducts()
    } else {
      notify('İşlem başarısız.')
    }
  }

  const submitReview = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!user || !reviewTarget) return
    const res = await fetch(`${API_URL}/api/products/${reviewTarget.productId}/reviews`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${user.token}` },
      body: JSON.stringify({ rating: reviewRating, comment: reviewComment })
    })
    if (res.ok) {
      setReviewTarget(null)
      setReviewRating(5)
      setReviewComment('')
      await fetchProducts()
      notify('Değerlendirmeniz kaydedildi, teşekkürler!')
    } else {
      const err = await res.json().catch(() => ({}))
      notify(err.message || 'Yorum kaydedilemedi.')
    }
  }

  const cartCount = cart.reduce((s, i) => s + i.quantity, 0)
  const cartTotal = cart.reduce((sum, i) => sum + (i.product.price + i.extraCost) * i.quantity, 0)
  const canManageProducts = user?.role === 'Admin' || user?.role === 'Seller'

  const dropProducts = products.filter(p => p.isLimitedDrop)
  const uniqueStoreCount = new Set(products.map(p => p.storeId)).size
  const totalStock = products.reduce((s, p) => s + p.stock, 0)

  const filteredProducts = products
    .filter(p => selectedCategory === 'Tümü' || p.categoryName === selectedCategory)
    .filter(p => {
      const q = searchQuery.trim().toLowerCase()
      if (!q) return true
      return p.name.toLowerCase().includes(q) || p.storeName.toLowerCase().includes(q) || p.categoryName.toLowerCase().includes(q)
    })
    .sort((a, b) => {
      if (sortBy === 'price-asc') return a.price - b.price
      if (sortBy === 'price-desc') return b.price - a.price
      if (sortBy === 'stock') return b.stock - a.stock
      return Number(b.isLimitedDrop) - Number(a.isLimitedDrop)
    })

  return (
    <div style={{ display: 'flex', flexDirection: 'column', minHeight: '100vh' }}>
      <nav className="navbar">
        <div className="brand" onClick={() => { setSelectedCategory('Tümü'); setSearchQuery('') }}>
          <img src="/logo.svg" alt="SınırlıÇarşı" />
          <div>Sınırlı<span>Çarşı</span></div>
        </div>

        <div className="search-wrap">
          <span className="search-icon">🔍</span>
          <input
            className="search-input"
            placeholder="Ürün, atölye veya kategori ara..."
            value={searchQuery}
            onChange={e => setSearchQuery(e.target.value)}
          />
        </div>

        <div className="nav-actions">
          {user ? (
            <>
              <span style={{ fontSize: '0.86rem', color: 'var(--text-muted)', fontWeight: 600 }}>
                {user.fullName}
              </span>
              <button className="btn btn-ghost" onClick={() => { fetchMyOrders(); setOrdersOpen(true) }}>
                📦 Siparişlerim
              </button>
              {canManageProducts && (
                <>
                  <button className="btn btn-ghost" onClick={() => { fetchSellerOrders(); setSellerOrdersOpen(true) }}>
                    🚚 Mağaza Siparişleri
                  </button>
                  <button className="btn btn-ghost" onClick={() => { setUploadInfo(null); setShowProductModal(true) }}>+ Ürün Ekle</button>
                </>
              )}
              <button className="btn btn-ghost" onClick={() => saveUser(null)}>Çıkış</button>
            </>
          ) : (
            <>
              <button className="btn btn-ghost" onClick={() => { setFullName(''); setEmail(''); setPassword(''); setAuthModal('login') }}>Giriş Yap</button>
              <button className="btn btn-dark" onClick={() => { setFullName(''); setEmail(''); setPassword(''); setAuthModal('register') }}>Kayıt Ol</button>
            </>
          )}
          <button className="btn btn-primary" onClick={() => setCartOpen(true)}>
            🛒 Sepet ({cartCount})
          </button>
        </div>
      </nav>

      {user?.role === 'Admin' && (
        <div style={{
          background: '#fef3c7',
          borderBottom: '1px solid #fde68a',
          padding: '0.55rem 2rem',
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'space-between',
          flexWrap: 'wrap',
          gap: '0.5rem'
        }}>
          <span style={{ fontSize: '0.82rem', fontWeight: 700, color: '#92400e' }}>
            Yönetici Sistem Araçları
          </span>
          <div style={{ display: 'flex', gap: '0.45rem', flexWrap: 'wrap' }}>
            <a className="btn btn-ghost" style={{ textDecoration: 'none', padding: '0.3rem 0.7rem', fontSize: '0.78rem', background: '#fff' }} href={`${API_URL}/swagger`} target="_blank" rel="noreferrer">Swagger API</a>
            <a className="btn btn-ghost" style={{ textDecoration: 'none', padding: '0.3rem 0.7rem', fontSize: '0.78rem', background: '#fff' }} href="http://localhost:8025" target="_blank" rel="noreferrer">Mailpit</a>
            <a className="btn btn-ghost" style={{ textDecoration: 'none', padding: '0.3rem 0.7rem', fontSize: '0.78rem', background: '#fff' }} href={`${API_URL}/health`} target="_blank" rel="noreferrer">Health</a>
          </div>
        </div>
      )}

      <div className="category-bar">
        <div className="category-pills">
          <button className={`cat-pill ${selectedCategory === 'Tümü' ? 'active' : ''}`} onClick={() => setSelectedCategory('Tümü')}>
            Tümü ({products.length})
          </button>
          {categories.map(c => (
            <button
              key={c.id}
              className={`cat-pill ${selectedCategory === c.name ? 'active' : ''}`}
              onClick={() => setSelectedCategory(c.name)}
            >
              {c.name}
            </button>
          ))}
        </div>
        <select className="sort-select" value={sortBy} onChange={e => setSortBy(e.target.value as typeof sortBy)}>
          <option value="featured">Öne Çıkanlar</option>
          <option value="price-asc">Fiyat: Artan</option>
          <option value="price-desc">Fiyat: Azalan</option>
          <option value="stock">Stok: Çoktan Aza</option>
        </select>
      </div>

      <main className="container" style={{ flex: 1 }}>
        <section className="hero">
          <div>
            <div className="hero-eyebrow">✦ Bağımsız Atölyeler • Kişiselleştirilebilir Tasarımlar</div>
            <h1>El Yapımı, <span>Sınırlı Üretim</span> Koleksiyonları Keşfet</h1>
            <p>
              Farklı atölyelerden ürünleri tek sepette topla, ismine özel özelleştir.
              Siparişlerin mağazalara göre otomatik paketlenir ve kargo takip koduyla doğrudan üreticisinden kapına ulaşır.
            </p>
          </div>
          <div className="hero-stats">
            <div className="stat-card">
              <div className="stat-value">{uniqueStoreCount}</div>
              <div className="stat-label">Atölye</div>
            </div>
            <div className="stat-card">
              <div className="stat-value">{dropProducts.length}</div>
              <div className="stat-label">Sınırlı Drop</div>
            </div>
            <div className="stat-card">
              <div className="stat-value">{totalStock}</div>
              <div className="stat-label">Kalan Stok</div>
            </div>
          </div>
        </section>

        <section className="trust-strip">
          <div className="trust-item"><span>🏷️</span><div><strong>Sınırlı Seri</strong>Numaralı butik üretim</div></div>
          <div className="trust-item"><span>✨</span><div><strong>Canlı Özelleştirme</strong>İsim baskı & hediye paketi</div></div>
          <div className="trust-item"><span>📦</span><div><strong>Kargo & İade</strong>Kolay takip ve güvenli iade</div></div>
          <div className="trust-item"><span>⭐</span><div><strong>Ürün Değerlendirmesi</strong>Teslimat sonrası yorum</div></div>
        </section>

        {lastOrder && (
          <section className="panel" style={{ borderColor: '#10b981', background: '#ecfdf5' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '0.6rem' }}>
              <h3 style={{ color: '#065f46' }}>✓ Demo Sipariş Oluşturuldu — {lastOrder.orderNumber}</h3>
              <div style={{ display: 'flex', gap: '0.5rem' }}>
                <button className="btn btn-dark" onClick={() => { fetchMyOrders(); setOrdersOpen(true) }}>Siparişlerime Git</button>
                <button className="btn btn-ghost" onClick={() => setLastOrder(null)}>Kapat</button>
              </div>
            </div>
            <p style={{ color: '#047857', fontSize: '0.9rem', marginBottom: '0.9rem' }}>
              <strong>{lastOrder.paymentMethod}</strong> ile ödenen <strong>{lastOrder.totalAmount.toLocaleString('tr-TR')} ₺</strong> tutarındaki siparişiniz {lastOrder.vendorOrders.length} ayrı atölye paketine bölündü. Teslimat: <em>{lastOrder.shippingAddress}</em>
            </p>
            <div className="grid">
              {lastOrder.vendorOrders.map(vo => (
                <div key={vo.vendorOrderId} style={{ background: '#fff', padding: '0.95rem', borderRadius: '10px', border: '1px solid #a7f3d0' }}>
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                    <strong>{vo.storeName}</strong>
                    <span className="badge badge-custom">{STATUS_LABELS[vo.status] || vo.status}</span>
                  </div>
                  <div style={{ fontSize: '0.84rem', color: '#44403c', marginTop: '0.45rem' }}>
                    Kargo: <strong>{vo.carrier}</strong> • Takip: <code>{vo.trackingCode}</code><br />
                    Ara Toplam: {vo.subTotal.toLocaleString('tr-TR')} ₺ • Atölye Payı: {vo.sellerPayout.toLocaleString('tr-TR')} ₺
                  </div>
                </div>
              ))}
            </div>
          </section>
        )}

        {dropProducts.length > 0 && !searchQuery && selectedCategory === 'Tümü' && (
          <section>
            <div className="section-head">
              <h2>🔥 Öne Çıkan Sınırlı Drop'lar</h2>
              <div className="carousel-controls">
                <button className="btn btn-ghost" onClick={() => scrollCarousel(-1)}>←</button>
                <button className="btn btn-ghost" onClick={() => scrollCarousel(1)}>→</button>
              </div>
            </div>
            <div className="carousel-track" ref={carouselRef}>
              {dropProducts.map(p => (
                <article className="card" key={`drop-${p.id}`}>
                  <div className="card-img-wrap" onClick={() => openStudio(p)}>
                    <img src={resolveImg(p.imageUrl)} alt={p.name} />
                    <div className="card-tag-top">
                      <span className="badge badge-drop">Sınırlı Drop</span>
                      {p.reviewCount > 0 && <span className="badge badge-custom">★ {p.averageRating} ({p.reviewCount})</span>}
                    </div>
                  </div>
                  <div className="card-body">
                    <div className="card-meta"><span>{p.storeName}</span><span>Stok: {p.stock}</span></div>
                    <h3 onClick={() => openStudio(p)}>{p.name}</h3>
                    <div className="price-row">
                      <div className="price">{p.price.toLocaleString('tr-TR')} ₺</div>
                      <button className="btn btn-dark" disabled={p.stock === 0} onClick={() => openStudio(p)} style={{ padding: '0.45rem 0.75rem', fontSize: '0.8rem' }}>
                        İncele & Özelleştir
                      </button>
                    </div>
                  </div>
                </article>
              ))}
            </div>
          </section>
        )}

        <section>
          <div className="section-head">
            <h2>{selectedCategory === 'Tümü' ? 'Tüm Koleksiyon' : selectedCategory} ({filteredProducts.length})</h2>
          </div>
          {filteredProducts.length === 0 ? (
            <div className="panel" style={{ textAlign: 'center', color: 'var(--text-muted)' }}>
              Aradığınız kriterlere uygun ürün bulunamadı.
            </div>
          ) : (
            <div className="grid">
              {filteredProducts.map(p => (
                <article className="card" key={p.id}>
                  <div className="card-img-wrap" onClick={() => openStudio(p)}>
                    <img src={resolveImg(p.imageUrl)} alt={p.name} />
                    <div className="card-tag-top">
                      {p.isLimitedDrop && <span className="badge badge-drop">Sınırlı Drop</span>}
                      {p.reviewCount > 0 ? (
                        <span className="badge badge-custom">★ {p.averageRating} ({p.reviewCount})</span>
                      ) : (
                        <span className="badge badge-custom">✦ Özelleştirilebilir</span>
                      )}
                    </div>
                  </div>
                  <div className="card-body">
                    <div className="card-meta">
                      <span>{p.storeName}</span>
                      <span>{p.categoryName}</span>
                    </div>
                    <h3 onClick={() => openStudio(p)}>{p.name}</h3>
                    <p className="card-desc">{p.description}</p>
                    <div className="price-row">
                      <div>
                        <div className="price">{p.price.toLocaleString('tr-TR')} ₺</div>
                        <small style={{ color: p.stock <= 5 ? '#b45309' : 'var(--text-muted)', fontWeight: 600 }}>
                          {p.stock === 0 ? 'Tükendi' : `Son ${p.stock} adet`}
                        </small>
                      </div>
                      <div style={{ display: 'flex', gap: '0.4rem' }}>
                        <button className="btn btn-ghost" disabled={p.stock === 0} onClick={() => openStudio(p)} style={{ padding: '0.48rem 0.68rem', fontSize: '0.8rem' }}>
                          Özelleştir
                        </button>
                        <button className="btn btn-primary" disabled={p.stock === 0} onClick={() => addToCart(p)} style={{ padding: '0.48rem 0.78rem', fontSize: '0.8rem' }}>
                          Sepete Ekle
                        </button>
                      </div>
                    </div>
                  </div>
                </article>
              ))}
            </div>
          )}
        </section>
      </main>

      {/* Sepet Çekmecesi */}
      {cartOpen && (
        <div className="drawer-backdrop" onClick={() => setCartOpen(false)}>
          <div className="drawer" onClick={e => e.stopPropagation()}>
            <div style={{ padding: '1.25rem 1.5rem', borderBottom: '1px solid var(--border)', display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <h3>Sepetim ({cartCount})</h3>
              <button className="btn btn-ghost" onClick={() => setCartOpen(false)}>✕</button>
            </div>
            <div style={{ flex: 1, overflowY: 'auto', padding: '1.25rem 1.5rem', display: 'flex', flexDirection: 'column', gap: '1rem' }}>
              {cart.length === 0 ? (
                <p style={{ color: 'var(--text-muted)', textAlign: 'center', marginTop: '2rem' }}>Sepetiniz şu an boş.</p>
              ) : cart.map(item => (
                <div key={item.key} style={{ display: 'flex', gap: '0.85rem', borderBottom: '1px solid var(--border)', paddingBottom: '1rem' }}>
                  <img src={resolveImg(item.product.imageUrl)} alt={item.product.name} style={{ width: '68px', height: '68px', objectFit: 'cover', borderRadius: '10px' }} />
                  <div style={{ flex: 1 }}>
                    <div style={{ fontWeight: 700, fontSize: '0.92rem' }}>{item.product.name}</div>
                    <div style={{ fontSize: '0.78rem', color: 'var(--text-muted)' }}>{item.product.storeName}</div>
                    {(item.customText || item.material !== 'Standart' || item.giftWrap) && (
                      <div style={{ fontSize: '0.76rem', color: 'var(--primary)', marginTop: '0.25rem' }}>
                        {item.customText ? `Yazı: "${item.customText}" ` : ''}
                        {item.material && item.material !== 'Standart' ? `• ${item.material} ` : ''}
                        {item.giftWrap ? '• Hediye Paketi' : ''}
                      </div>
                    )}
                    <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginTop: '0.5rem' }}>
                      <strong style={{ fontSize: '0.92rem' }}>
                        {((item.product.price + item.extraCost) * item.quantity).toLocaleString('tr-TR')} ₺
                      </strong>
                      <div style={{ display: 'flex', alignItems: 'center', gap: '0.4rem' }}>
                        <button className="btn btn-ghost" style={{ padding: '0.2rem 0.55rem' }} onClick={() => updateCartQty(item.key, -1)}>-</button>
                        <span style={{ fontWeight: 600, fontSize: '0.88rem' }}>{item.quantity}</span>
                        <button className="btn btn-ghost" style={{ padding: '0.2rem 0.55rem' }} onClick={() => updateCartQty(item.key, 1)}>+</button>
                      </div>
                    </div>
                  </div>
                </div>
              ))}
            </div>
            <div style={{ padding: '1.25rem 1.5rem', borderTop: '1px solid var(--border)', background: 'var(--surface-alt)' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: '0.9rem', fontSize: '1.05rem' }}>
                <span>Toplam</span>
                <strong>{cartTotal.toLocaleString('tr-TR')} ₺</strong>
              </div>
              <button className="btn btn-primary" style={{ width: '100%', padding: '0.8rem' }} disabled={cart.length === 0} onClick={openCheckout}>
                Ödemeye Geç →
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Ödeme Modalı */}
      {checkoutOpen && (
        <div className="modal-backdrop" onClick={() => setCheckoutOpen(false)}>
          <div className="panel" style={{ width: '100%', maxWidth: '520px', marginBottom: 0, maxHeight: '92vh', overflowY: 'auto' }} onClick={e => e.stopPropagation()}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '1rem' }}>
              <h2>💳 Teslimat & Demo Ödeme</h2>
              <button className="btn btn-ghost" onClick={() => setCheckoutOpen(false)}>✕</button>
            </div>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', background: 'var(--surface-alt)', padding: '0.75rem 1rem', borderRadius: '10px', marginBottom: '1rem' }}>
              <span style={{ fontSize: '0.88rem' }}>Ödenecek Tutar ({cartCount} ürün)</span>
              <strong style={{ fontSize: '1.15rem', color: 'var(--primary)' }}>{cartTotal.toLocaleString('tr-TR')} ₺</strong>
            </div>
            <form onSubmit={submitPaymentAndOrder} style={{ display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                <strong style={{ fontSize: '0.88rem' }}>Teslimat Adresi</strong>
                <button type="button" className="btn btn-ghost" style={{ padding: '0.28rem 0.6rem', fontSize: '0.76rem' }} onClick={fillTestCard}>
                  ⚡ Test Bilgilerini Doldur
                </button>
              </div>
              <input className="input" placeholder="İl / İlçe (örn. Van / İpekyolu)" value={shipCity} onChange={e => setShipCity(e.target.value)} required />
              <textarea className="input" style={{ minHeight: '64px' }} placeholder="Açık teslimat adresi..." value={shipAddress} onChange={e => setShipAddress(e.target.value)} required />

              <p style={{ fontSize: '0.85rem', color: 'var(--text-muted)' }}>Bu bir portföy demosudur. Gerçek ödeme alınmaz; gerçek kart veya kişisel adres bilgisi girmeyin.</p>
              <strong style={{ fontSize: '0.88rem', marginTop: '0.35rem' }}>Kart Bilgileri (Simülasyon)</strong>
              <input className="input" placeholder="Kart Üzerindeki İsim" value={cardHolder} onChange={e => setCardHolder(e.target.value)} required />
              <input className="input" placeholder="Kart Numarası (örn. 4543 6012 3456 4242)" maxLength={19} value={cardNumber} onChange={e => setCardNumber(e.target.value)} required />
              <div style={{ display: 'flex', gap: '0.75rem' }}>
                <input className="input" placeholder="SKT (AA/YY)" maxLength={5} value={cardExpiry} onChange={e => setCardExpiry(e.target.value)} required />
                <input className="input" placeholder="CVV" maxLength={4} value={cardCvv} onChange={e => setCardCvv(e.target.value)} required />
              </div>

              <button className="btn btn-primary" type="submit" disabled={isPaying} style={{ marginTop: '0.5rem', padding: '0.85rem', fontSize: '0.96rem' }}>
                {isPaying ? 'Demo Sipariş Oluşturuluyor...' : `${cartTotal.toLocaleString('tr-TR')} ₺ • Demo Siparişini Onayla`}
              </button>
            </form>
          </div>
        </div>
      )}

      {/* Siparişlerim + İade Talebi + Değerlendirme */}
      {ordersOpen && (
        <div className="modal-backdrop" onClick={() => setOrdersOpen(false)}>
          <div className="panel" style={{ width: '100%', maxWidth: '780px', marginBottom: 0, maxHeight: '88vh', overflowY: 'auto' }} onClick={e => e.stopPropagation()}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '1.15rem' }}>
              <h2>📦 Siparişlerim, Kargo & İade</h2>
              <button className="btn btn-ghost" onClick={() => setOrdersOpen(false)}>✕</button>
            </div>
            {myOrders.length === 0 ? (
              <p style={{ color: 'var(--text-muted)', textAlign: 'center', padding: '2rem 0' }}>Henüz bir siparişiniz bulunmuyor.</p>
            ) : (
              <div style={{ display: 'flex', flexDirection: 'column', gap: '1.15rem' }}>
                {myOrders.map(ord => (
                  <div key={ord.orderId} style={{ border: '1px solid var(--border)', borderRadius: '14px', padding: '1rem 1.15rem', background: 'var(--bg)' }}>
                    <div style={{ display: 'flex', justifyContent: 'space-between', flexWrap: 'wrap', gap: '0.5rem', marginBottom: '0.6rem' }}>
                      <div>
                        <strong>{ord.orderNumber}</strong>
                        <span style={{ fontSize: '0.8rem', color: 'var(--text-muted)', marginLeft: '0.6rem' }}>
                          {new Date(ord.createdAtUtc).toLocaleString('tr-TR')}
                        </span>
                      </div>
                      <strong style={{ color: 'var(--primary)' }}>{ord.totalAmount.toLocaleString('tr-TR')} ₺</strong>
                    </div>
                    <div style={{ fontSize: '0.82rem', color: 'var(--text-muted)', marginBottom: '0.85rem' }}>
                      💳 {ord.paymentMethod} ({ord.paymentStatus}) • 📍 {ord.shippingAddress}
                    </div>
                    <div style={{ display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
                      {ord.vendorOrders.map(vo => {
                        const isReturnFlow = vo.status === 'ReturnRequested' || vo.status === 'Refunded'
                        const stepIdx = STATUS_STEPS.indexOf(vo.status as typeof STATUS_STEPS[number])
                        return (
                          <div key={vo.vendorOrderId} style={{ background: '#fff', border: '1px solid var(--border)', borderRadius: '10px', padding: '0.85rem' }}>
                            <div style={{ display: 'flex', justifyContent: 'space-between', flexWrap: 'wrap', gap: '0.4rem', marginBottom: '0.5rem' }}>
                              <strong>🏪 {vo.storeName}</strong>
                              <span style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>
                                🚚 {vo.carrier} • Takip: <strong>{vo.trackingCode}</strong>
                              </span>
                            </div>

                            {isReturnFlow ? (
                              <div style={{ padding: '0.55rem 0.75rem', borderRadius: '8px', margin: '0.5rem 0', fontSize: '0.82rem', background: vo.status === 'Refunded' ? '#ecfdf5' : '#fef2f2', color: vo.status === 'Refunded' ? '#065f46' : '#991b1b', border: '1px solid currentColor' }}>
                                <strong>{STATUS_LABELS[vo.status]}</strong> {vo.returnReason ? `— Sebep: ${vo.returnReason}` : ''}
                              </div>
                            ) : (
                              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: '0.35rem', margin: '0.6rem 0' }}>
                                {STATUS_STEPS.map((st, idx) => {
                                  const done = stepIdx >= idx
                                  return (
                                    <div key={st} style={{
                                      textAlign: 'center',
                                      padding: '0.35rem 0.25rem',
                                      borderRadius: '8px',
                                      fontSize: '0.73rem',
                                      fontWeight: 700,
                                      background: done ? '#fef3c7' : '#f5f5f4',
                                      color: done ? '#92400e' : '#a8a29e',
                                      border: done ? '1px solid #f59e0b' : '1px solid #e7e5e4'
                                    }}>
                                      {done ? '✓ ' : ''}{STATUS_LABELS[st]}
                                    </div>
                                  )
                                })}
                              </div>
                            )}

                            <div style={{ display: 'flex', flexDirection: 'column', gap: '0.35rem', fontSize: '0.83rem', marginTop: '0.5rem' }}>
                              {vo.items.map((it, idx) => (
                                <div key={idx} style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '0.5rem' }}>
                                  <span>• {it.productName} × {it.quantity} ({(it.unitPrice * it.quantity).toLocaleString('tr-TR')} ₺)</span>
                                  {(vo.status === 'Delivered' || vo.status === 'ReturnRequested' || vo.status === 'Refunded') && (
                                    <button
                                      className="btn btn-ghost"
                                      style={{ padding: '0.22rem 0.55rem', fontSize: '0.75rem' }}
                                      onClick={() => { setReviewTarget({ productId: it.productId, productName: it.productName }); setReviewRating(5); setReviewComment('') }}
                                    >
                                      ⭐ Değerlendir
                                    </button>
                                  )}
                                </div>
                              ))}
                            </div>

                            {vo.status === 'Delivered' && (
                              <div style={{ marginTop: '0.65rem', paddingTop: '0.65rem', borderTop: '1px solid var(--border)' }}>
                                {returnTargetId === vo.vendorOrderId ? (
                                  <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
                                    <input
                                      className="input"
                                      style={{ flex: 1, minWidth: '200px' }}
                                      placeholder="İade sebebinizi kısaca yazın..."
                                      value={returnReason}
                                      onChange={e => setReturnReason(e.target.value)}
                                    />
                                    <button className="btn btn-primary" style={{ padding: '0.45rem 0.8rem', fontSize: '0.8rem' }} onClick={() => submitReturnRequest(vo.vendorOrderId)}>Gönder</button>
                                    <button className="btn btn-ghost" style={{ padding: '0.45rem 0.7rem', fontSize: '0.8rem' }} onClick={() => setReturnTargetId(null)}>Vazgeç</button>
                                  </div>
                                ) : (
                                  <button className="btn btn-ghost" style={{ padding: '0.32rem 0.7rem', fontSize: '0.78rem', color: '#b91c1c' }} onClick={() => { setReturnTargetId(vo.vendorOrderId); setReturnReason('') }}>
                                    ↩️ İade Talep Et
                                  </button>
                                )}
                              </div>
                            )}
                          </div>
                        )
                      })}
                    </div>
                  </div>
                ))}
              </div>
            )}
          </div>
        </div>
      )}

      {/* Ürün Değerlendirme Modalı */}
      {reviewTarget && (
        <div className="modal-backdrop" onClick={() => setReviewTarget(null)}>
          <div className="panel" style={{ width: '100%', maxWidth: '440px', marginBottom: 0 }} onClick={e => e.stopPropagation()}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '0.9rem' }}>
              <h3>⭐ Ürünü Değerlendir</h3>
              <button className="btn btn-ghost" onClick={() => setReviewTarget(null)}>✕</button>
            </div>
            <p style={{ fontSize: '0.86rem', color: 'var(--text-muted)', marginBottom: '0.85rem' }}>{reviewTarget.productName}</p>
            <form onSubmit={submitReview} style={{ display: 'flex', flexDirection: 'column', gap: '0.85rem' }}>
              <div style={{ display: 'flex', gap: '0.4rem', fontSize: '1.6rem' }}>
                {[1, 2, 3, 4, 5].map(star => (
                  <button
                    key={star}
                    type="button"
                    onClick={() => setReviewRating(star)}
                    style={{ background: 'none', border: 'none', cursor: 'pointer', color: star <= reviewRating ? '#f59e0b' : '#d6d3d1', fontSize: '1.7rem' }}
                  >
                    ★
                  </button>
                ))}
              </div>
              <textarea className="input" style={{ minHeight: '85px' }} placeholder="Ürün kalitesi ve deneyiminiz hakkında yorumunuz..." value={reviewComment} onChange={e => setReviewComment(e.target.value)} required />
              <button className="btn btn-primary" type="submit" style={{ padding: '0.75rem' }}>Yorumu Gönder</button>
            </form>
          </div>
        </div>
      )}

      {/* Satıcı / Yönetici Mağaza Siparişleri & İade Onayı */}
      {sellerOrdersOpen && (
        <div className="modal-backdrop" onClick={() => setSellerOrdersOpen(false)}>
          <div className="panel" style={{ width: '100%', maxWidth: '820px', marginBottom: 0, maxHeight: '88vh', overflowY: 'auto' }} onClick={e => e.stopPropagation()}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '1.15rem' }}>
              <h2>🚚 Mağaza Siparişleri, Kargo & İade Yönetimi</h2>
              <button className="btn btn-ghost" onClick={() => setSellerOrdersOpen(false)}>✕</button>
            </div>
            {sellerOrders.length === 0 ? (
              <p style={{ color: 'var(--text-muted)', textAlign: 'center', padding: '2rem 0' }}>Mağazanıza düşen sipariş bulunmuyor.</p>
            ) : (
              <div style={{ display: 'flex', flexDirection: 'column', gap: '0.9rem' }}>
                {sellerOrders.map(so => (
                  <div key={so.vendorOrderId} style={{
                    border: so.status === 'ReturnRequested' ? '2px solid #dc2626' : '1px solid var(--border)',
                    borderRadius: '12px',
                    padding: '1rem',
                    background: so.status === 'ReturnRequested' ? '#fef2f2' : 'var(--bg)'
                  }}>
                    <div style={{ display: 'flex', justifyContent: 'space-between', flexWrap: 'wrap', gap: '0.5rem', marginBottom: '0.45rem' }}>
                      <div>
                        <strong>{so.orderNumber}</strong> • <span>{so.storeName}</span>
                      </div>
                      <span className="badge badge-custom">{STATUS_LABELS[so.status] || so.status}</span>
                    </div>
                    <div style={{ fontSize: '0.83rem', color: 'var(--text-muted)', marginBottom: '0.6rem' }}>
                      Müşteri: <strong>{so.customerName}</strong> • Adres: {so.shippingAddress}<br />
                      Toplam: {so.subTotal.toLocaleString('tr-TR')} ₺ • Atölye Payı: <strong>{so.sellerPayout.toLocaleString('tr-TR')} ₺</strong> • Kargo: {so.carrier} (<code>{so.trackingCode}</code>)
                    </div>

                    {so.status === 'ReturnRequested' ? (
                      <div style={{ background: '#fff', padding: '0.75rem', borderRadius: '8px', border: '1px solid #fecaca' }}>
                        <div style={{ fontSize: '0.84rem', color: '#991b1b', marginBottom: '0.6rem' }}>
                          <strong>İade Talebi Sebebi:</strong> {so.returnReason}
                        </div>
                        <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
                          <button className="btn btn-primary" style={{ padding: '0.4rem 0.8rem', fontSize: '0.8rem' }} onClick={() => decideReturn(so.vendorOrderId, true)}>
                            ✓ İadeyi Onayla (Stok Geri Ekle)
                          </button>
                          <button className="btn btn-ghost" style={{ padding: '0.4rem 0.8rem', fontSize: '0.8rem' }} onClick={() => decideReturn(so.vendorOrderId, false)}>
                            ✕ Talebi Reddet
                          </button>
                        </div>
                      </div>
                    ) : so.status === 'Refunded' ? (
                      <div style={{ fontSize: '0.82rem', color: '#065f46', fontWeight: 600 }}>✓ İade tamamlandı ve ürün stoğu geri eklendi.</div>
                    ) : (
                      <div style={{ display: 'flex', gap: '0.45rem', flexWrap: 'wrap' }}>
                        {STATUS_STEPS.map(st => (
                          <button
                            key={st}
                            className={`btn ${so.status === st ? 'btn-primary' : 'btn-ghost'}`}
                            style={{ padding: '0.35rem 0.7rem', fontSize: '0.78rem' }}
                            onClick={() => updateVendorStatus(so.vendorOrderId, st, so.carrier, so.trackingCode)}
                          >
                            {STATUS_LABELS[st]}
                          </button>
                        ))}
                      </div>
                    )}
                  </div>
                ))}
              </div>
            )}
          </div>
        </div>
      )}

      {/* Ürün Detay, Kişiselleştirme & Müşteri Yorumları */}
      {studioProduct && (
        <div className="modal-backdrop" onClick={() => setStudioProduct(null)}>
          <div className="studio-modal" style={{ maxHeight: '92vh', overflowY: 'auto' }} onClick={e => e.stopPropagation()}>
            <div style={{ position: 'relative', background: '#1c1917', minHeight: '340px' }}>
              <img src={resolveImg(studioProduct.imageUrl)} alt={studioProduct.name} style={{ width: '100%', height: '100%', objectFit: 'cover', display: 'block' }} />
              <div style={{
                position: 'absolute', bottom: '14px', left: '14px', right: '14px',
                background: 'rgba(28, 25, 23, 0.86)', backdropFilter: 'blur(8px)', color: '#fff',
                padding: '0.75rem 1rem', borderRadius: '12px', border: '1px solid rgba(251, 191, 36, 0.45)'
              }}>
                <div style={{ fontSize: '0.74rem', color: '#d6d3d1' }}>Canlı Önizleme • {customMaterial}</div>
                <div style={{ fontWeight: 700, color: '#fbbf24', fontSize: '0.98rem', marginTop: '0.15rem' }}>
                  {customText.trim() ? `“${customText}”` : studioProduct.name} {customGiftWrap ? ' • 🎁 Hediye Paketi' : ''}
                </div>
              </div>
            </div>
            <div style={{ padding: '1.6rem', display: 'flex', flexDirection: 'column', gap: '0.9rem' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start' }}>
                <div>
                  <span className="badge badge-store">{studioProduct.storeName}</span>
                  {studioProduct.reviewCount > 0 && (
                    <span className="badge badge-custom" style={{ marginLeft: '0.4rem' }}>★ {studioProduct.averageRating} ({studioProduct.reviewCount} yorum)</span>
                  )}
                  <h2 style={{ fontSize: '1.3rem', marginTop: '0.4rem' }}>{studioProduct.name}</h2>
                </div>
                <button className="btn btn-ghost" onClick={() => setStudioProduct(null)}>✕</button>
              </div>
              <p style={{ fontSize: '0.88rem', color: 'var(--text-muted)' }}>{studioProduct.description}</p>

              <div style={{ borderTop: '1px solid var(--border)', paddingTop: '0.9rem', display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
                <strong style={{ fontSize: '0.9rem' }}>✦ Ürünü Kişiselleştir</strong>
                <input className="input" maxLength={35} placeholder="İsme özel baskı / kazıma yazısı (+75 ₺)" value={customText} onChange={e => setCustomText(e.target.value)} />
                <select className="input" value={customMaterial} onChange={e => setCustomMaterial(e.target.value)}>
                  <option value="Standart">Standart Materyal (+0 ₺)</option>
                  <option value="Özel Doku">Özel Doku / El İşçiliği (+60 ₺)</option>
                  <option value="Premium">Premium Koleksiyon Materyali (+120 ₺)</option>
                </select>
                <label style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', fontSize: '0.88rem', cursor: 'pointer' }}>
                  <input type="checkbox" checked={customGiftWrap} onChange={e => setCustomGiftWrap(e.target.checked)} />
                  Özel Atölye Hediye Paketi (+45 ₺)
                </label>
              </div>

              <button className="btn btn-primary" style={{ width: '100%', padding: '0.8rem', fontSize: '0.95rem' }} onClick={addCustomizedToCart}>
                Sepete Ekle • {(studioProduct.price + calcExtra(customText, customMaterial, customGiftWrap)).toLocaleString('tr-TR')} ₺
              </button>

              {/* Müşteri Yorumları */}
              <div style={{ borderTop: '1px solid var(--border)', paddingTop: '0.9rem' }}>
                <strong style={{ fontSize: '0.9rem' }}>⭐ Müşteri Değerlendirmeleri ({studioReviews.length})</strong>
                {studioReviews.length === 0 ? (
                  <p style={{ fontSize: '0.82rem', color: 'var(--text-muted)', marginTop: '0.45rem' }}>
                    Henüz değerlendirme yapılmamış. Ürünü teslim aldıktan sonra Siparişlerim ekranından yorum yapabilirsiniz.
                  </p>
                ) : (
                  <div style={{ display: 'flex', flexDirection: 'column', gap: '0.6rem', marginTop: '0.6rem', maxHeight: '180px', overflowY: 'auto' }}>
                    {studioReviews.map(r => (
                      <div key={r.id} style={{ background: 'var(--bg)', padding: '0.65rem 0.8rem', borderRadius: '8px', border: '1px solid var(--border)' }}>
                        <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '0.8rem' }}>
                          <strong>{r.userName}</strong>
                          <span style={{ color: '#d97706', fontWeight: 700 }}>{'★'.repeat(r.rating)}{'☆'.repeat(5 - r.rating)}</span>
                        </div>
                        <p style={{ fontSize: '0.82rem', color: 'var(--text-muted)', marginTop: '0.25rem' }}>{r.comment}</p>
                      </div>
                    ))}
                  </div>
                )}
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Giriş / Kayıt Modalı */}
      {authModal && (
        <div className="modal-backdrop" onClick={() => setAuthModal(null)}>
          <div className="panel" style={{ width: '100%', maxWidth: '410px', marginBottom: 0 }} onClick={e => e.stopPropagation()}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '1.15rem' }}>
              <h2>{authModal === 'login' ? 'Giriş Yap' : 'Yeni Hesap Oluştur'}</h2>
              <button className="btn btn-ghost" onClick={() => setAuthModal(null)}>✕</button>
            </div>
            <form onSubmit={handleAuthSubmit} style={{ display: 'flex', flexDirection: 'column', gap: '0.8rem' }}>
              {authModal === 'register' && (
                <>
                  <input className="input" placeholder="Ad Soyad" value={fullName} onChange={e => setFullName(e.target.value)} required />
                  <select className="input" value={role} onChange={e => setRole(e.target.value as 'Customer' | 'Seller')}>
                    <option value="Customer">Müşteri Hesabı</option>
                    <option value="Seller">Satıcı (Atölye) Hesabı</option>
                  </select>
                </>
              )}
              <input className="input" type="email" placeholder="E-posta adresi" value={email} onChange={e => setEmail(e.target.value)} required />
              <input className="input" type="password" placeholder="Şifre" minLength={authModal === 'register' ? 12 : undefined} maxLength={128} value={password} onChange={e => setPassword(e.target.value)} required />
              <button className="btn btn-primary" type="submit" style={{ marginTop: '0.3rem', padding: '0.75rem' }}>
                {authModal === 'login' ? 'Giriş Yap' : 'Kayıt Ol'}
              </button>
            </form>
          </div>
        </div>
      )}

      {/* Yeni Ürün Ekleme Modalı (Doğrudan Görsel Yükleme + WebP Optimizasyon) */}
      {showProductModal && (
        <div className="modal-backdrop" onClick={() => setShowProductModal(false)}>
          <div className="panel" style={{ width: '100%', maxWidth: '480px', marginBottom: 0, maxHeight: '92vh', overflowY: 'auto' }} onClick={e => e.stopPropagation()}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '1.15rem' }}>
              <h2>Yeni Ürün Ekle</h2>
              <button className="btn btn-ghost" onClick={() => setShowProductModal(false)}>✕</button>
            </div>
            <form onSubmit={handleCreateProduct} style={{ display: 'flex', flexDirection: 'column', gap: '0.8rem' }}>
              <input className="input" placeholder="Ürün Adı" value={prodName} onChange={e => setProdName(e.target.value)} required />
              <textarea className="input" style={{ minHeight: '75px' }} placeholder="Ürün Açıklaması" value={prodDesc} onChange={e => setProdDesc(e.target.value)} required />
              <div style={{ display: 'flex', gap: '0.75rem' }}>
                <input className="input" type="number" min="1" placeholder="Fiyat (₺)" value={prodPrice} onChange={e => setProdPrice(e.target.value)} required />
                <input className="input" type="number" min="1" placeholder="Stok Adedi" value={prodStock} onChange={e => setProdStock(e.target.value)} required />
              </div>
              <select className="input" value={prodCategoryId} onChange={e => setProdCategoryId(e.target.value)} required>
                {categories.map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
              </select>

              <div style={{ border: '1px dashed var(--border)', borderRadius: '10px', padding: '0.85rem', background: 'var(--bg)' }}>
                <label style={{ display: 'block', fontSize: '0.84rem', fontWeight: 600, marginBottom: '0.45rem' }}>
                  📷 Ürün Fotoğrafı Yükle (Otomatik Küçültme & WebP)
                </label>
                <input type="file" accept="image/*" onChange={handleImageFileChange} disabled={isUploadingImg} style={{ fontSize: '0.82rem', width: '100%' }} />
                {isUploadingImg && <div style={{ fontSize: '0.78rem', color: 'var(--primary)', marginTop: '0.4rem' }}>Optimize ediliyor ve yükleniyor...</div>}
                {uploadInfo && <div style={{ fontSize: '0.78rem', color: '#059669', marginTop: '0.4rem', fontWeight: 600 }}>✓ {uploadInfo}</div>}
                {prodImage && (
                  <img src={resolveImg(prodImage)} alt="Önizleme" style={{ width: '100%', height: '140px', objectFit: 'cover', borderRadius: '8px', marginTop: '0.6rem' }} />
                )}
              </div>

              <label style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', fontSize: '0.88rem' }}>
                <input type="checkbox" checked={prodIsDrop} onChange={e => setProdIsDrop(e.target.checked)} />
                Sınırlı Stok (Drop) ürünü olarak işaretle
              </label>
              <button className="btn btn-primary" type="submit" disabled={isUploadingImg} style={{ padding: '0.75rem' }}>Ürünü Yayınla</button>
            </form>
          </div>
        </div>
      )}

      <footer style={{
        borderTop: '1px solid var(--border)',
        background: 'var(--surface)',
        padding: '1.5rem 2rem',
        textAlign: 'center',
        color: 'var(--text-muted)',
        fontSize: '0.85rem'
      }}>
        © 2026 SınırlıÇarşı — Bağımsız Atölyeler & Sınırlı Üretim Pazar Yeri
      </footer>

      {toast && <div className="toast">{toast}</div>}
    </div>
  )
}
