
import { useCallback, useEffect, useState } from 'react'
import './App.css'

const PAGE_SIZE = 10

const ROLES = [
  { value: 'StandardUser', label: 'Usuario estándar' },
  { value: 'AreaHead', label: 'Jefe de área' },
  { value: 'Manager', label: 'Gerente' },
  { value: 'Admin', label: 'Administrador' }
]

const emptyUserForm = {
  fullName: '',
  email: '',
  password: '',
  role: 'StandardUser',
  areaId: '',
  managedAreaIds: []
}

const emptyAreaForm = {
  name: '',
  description: ''
}

const AUDIT_ACTIONS = [
  { value: '', label: 'Todas las acciones' },
  { value: 'LoginSuccess', label: 'Inicio de sesión' },
  { value: 'LoginFailed', label: 'Inicio de sesión fallido' },
  { value: 'Logout', label: 'Cierre de sesión' },
  { value: 'FileUploaded', label: 'Archivo cargado' },
  { value: 'FileDownloaded', label: 'Archivo descargado' },
  { value: 'FileDeleted', label: 'Archivo eliminado' },
  { value: 'AccessDenied', label: 'Acceso denegado' }
]

function auditActionLabel(action) {
  return AUDIT_ACTIONS.find(item => item.value === action)?.label || action
}

function formatSize(bytes) {
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`
  return `${(bytes / (1024 * 1024)).toFixed(2)} MB`
}

function formatDate(value) {
  return new Date(value).toLocaleString('es-GT', {
    dateStyle: 'short',
    timeStyle: 'short'
  })
}

function App() {
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [user, setUser] = useState(null)
  const [loading, setLoading] = useState(false)
  const [checkingSession, setCheckingSession] = useState(true)
  const [error, setError] = useState('')

  const [files, setFiles] = useState([])
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const [totalPages, setTotalPages] = useState(0)
  const [totalItems, setTotalItems] = useState(0)
  const [loadingFiles, setLoadingFiles] = useState(false)
  const [uploading, setUploading] = useState(false)
  const [message, setMessage] = useState('')

  const [activeSection, setActiveSection] = useState('files')

  const [adminUsers, setAdminUsers] = useState([])
  const [areas, setAreas] = useState([])
  const [loadingUsers, setLoadingUsers] = useState(false)
  const [loadingAreas, setLoadingAreas] = useState(false)

  const [auditRecords, setAuditRecords] = useState([])
  const [auditAction, setAuditAction] = useState('')
  const [auditPage, setAuditPage] = useState(1)
  const [auditTotalPages, setAuditTotalPages] = useState(0)
  const [auditTotalRecords, setAuditTotalRecords] = useState(0)
  const [loadingAudit, setLoadingAudit] = useState(false)

  const [showUserForm, setShowUserForm] = useState(false)
  const [editingUserId, setEditingUserId] = useState(null)
  const [userForm, setUserForm] = useState(emptyUserForm)
  const [savingUser, setSavingUser] = useState(false)

  const [showAreaForm, setShowAreaForm] = useState(false)
  const [editingAreaId, setEditingAreaId] = useState(null)
  const [areaForm, setAreaForm] = useState(emptyAreaForm)
  const [savingArea, setSavingArea] = useState(false)

  // Recuperar sesión al abrir o actualizar la aplicación.
  useEffect(() => {
    async function restoreSession() {
      try {
        const response = await fetch('/api/auth/me', {
          credentials: 'include'
        })

        if (response.ok) {
          const currentUser = await response.json()
          setUser(currentUser)
        }
      } catch (err) {
        console.error('No fue posible recuperar la sesión:', err)
      } finally {
        setCheckingSession(false)
      }
    }

    restoreSession()
  }, [])

  async function handleLogin(event) {
    event.preventDefault()
    setError('')
    setMessage('')
    setLoading(true)

    try {
      const response = await fetch('/api/auth/login', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        credentials: 'include',
        body: JSON.stringify({
          email,
          password,
          rememberMe: false
        })
      })

      const data = await response.json()

      if (!response.ok) {
        throw new Error(data.message || 'Credenciales incorrectas.')
      }

      setUser(data.user)
      setPassword('')
    } catch (err) {
      setError(err.message || 'No fue posible conectar con el servidor.')
    } finally {
      setLoading(false)
    }
  }

  const loadFiles = useCallback(async () => {
    if (!user) return

    setLoadingFiles(true)
    setError('')

    try {
      const params = new URLSearchParams({
        search,
        page: String(page),
        pageSize: String(PAGE_SIZE)
      })

      const response = await fetch(`/api/files?${params}`, {
        credentials: 'include'
      })

      if (response.status === 401) {
        setUser(null)
        throw new Error('Tu sesión ha expirado. Inicia sesión nuevamente.')
      }

      if (!response.ok) {
        throw new Error('No fue posible cargar los archivos.')
      }

      const data = await response.json()

      setFiles(data.items || [])
      setTotalPages(data.totalPages || 0)
      setTotalItems(data.totalItems || 0)
    } catch (err) {
      setError(err.message || 'Error al consultar los archivos.')
    } finally {
      setLoadingFiles(false)
    }
  }, [user, search, page])

  useEffect(() => {
    if (user && activeSection === 'files') {
      loadFiles()
    }
  }, [user, activeSection, loadFiles])

  const loadAudit = useCallback(async () => {
    if (!user || !['Admin', 'Manager'].includes(user.role)) return

    setLoadingAudit(true)
    setError('')

    try {
      const params = new URLSearchParams({
        page: String(auditPage),
        pageSize: String(PAGE_SIZE)
      })

      if (auditAction) params.set('action', auditAction)

      const response = await fetch(`/api/audit?${params}`, {
        credentials: 'include'
      })

      if (response.status === 401) {
        setUser(null)
        throw new Error('Tu sesión ha expirado. Inicia sesión nuevamente.')
      }

      if (response.status === 403) {
        throw new Error('No tienes permisos para consultar el historial.')
      }

      if (!response.ok) {
        throw new Error('No fue posible cargar el historial de auditoría.')
      }

      const data = await response.json()
      setAuditRecords(data.records || [])
      setAuditTotalPages(data.totalPages || 0)
      setAuditTotalRecords(data.totalRecords || 0)
    } catch (err) {
      setError(err.message || 'Error al consultar el historial.')
    } finally {
      setLoadingAudit(false)
    }
  }, [user, auditAction, auditPage])

  useEffect(() => {
    if (user && activeSection === 'audit') {
      loadAudit()
    }
  }, [user, activeSection, loadAudit])

  // Consultar usuarios y áreas para administración.
  async function loadAdminData() {
    setLoadingUsers(true)
    setLoadingAreas(true)
    setError('')

    try {
      const [usersResponse, areasResponse] = await Promise.all([
        fetch('/api/admin/users', { credentials: 'include' }),
        fetch('/api/admin/areas', { credentials: 'include' })
      ])

      if (usersResponse.status === 401 || areasResponse.status === 401) {
        setUser(null)
        throw new Error('Tu sesión ha expirado.')
      }

      if (!usersResponse.ok || !areasResponse.ok) {
        throw new Error('No fue posible consultar los datos administrativos.')
      }

      const usersData = await usersResponse.json()
      const areasData = await areasResponse.json()

      setAdminUsers(usersData)
      setAreas(areasData)
    } catch (err) {
      setError(err.message || 'Error al cargar la administración.')
    } finally {
      setLoadingUsers(false)
      setLoadingAreas(false)
    }
  }

  function openAdminUsers() {
    setActiveSection('users')
    setShowUserForm(false)
    setShowAreaForm(false)
    setEditingUserId(null)
    setEditingAreaId(null)
    setUserForm(emptyUserForm)
    setError('')
    setMessage('')
    loadAdminData()
  }

  function openAdminAreas() {
    setActiveSection('areas')
    setShowUserForm(false)
    setShowAreaForm(false)
    setEditingUserId(null)
    setEditingAreaId(null)
    setError('')
    setMessage('')
    loadAdminData()
  }

  function updateUserField(field, value) {
    setUserForm(current => ({
      ...current,
      [field]: value
    }))
  }

  function openCreateUser() {
    setEditingUserId(null)
    setUserForm(emptyUserForm)
    setShowUserForm(true)
    setShowAreaForm(false)
    setError('')
    setMessage('')
  }

  function openEditUser(selectedUser) {
    setEditingUserId(selectedUser.id)
    setUserForm({
      fullName: selectedUser.fullName || '',
      email: selectedUser.email || '',
      password: '',
      role: selectedUser.role || 'StandardUser',
      areaId: selectedUser.areaId || '',
      managedAreaIds: []
    })

    setShowUserForm(true)
    setShowAreaForm(false)
    setError('')
    setMessage('')
  }

  async function submitUserForm(event) {
    event.preventDefault()
    setSavingUser(true)
    setError('')
    setMessage('')

    try {
      const payload = {
        fullName: userForm.fullName.trim(),
        email: userForm.email.trim(),
        role: userForm.role,
        areaId: userForm.areaId || null,
        managedAreaIds: userForm.role === 'Manager'
          ? userForm.managedAreaIds
          : []
      }

      if (!editingUserId) {
        payload.password = userForm.password
      }

      const response = await fetch(
        editingUserId
          ? `/api/admin/users/${editingUserId}`
          : '/api/admin/users',
        {
          method: editingUserId ? 'PUT' : 'POST',
          headers: { 'Content-Type': 'application/json' },
          credentials: 'include',
          body: JSON.stringify(payload)
        }
      )

      const result = await response.json().catch(() => null)

      if (!response.ok) {
        const detail = typeof result === 'string'
          ? result
          : result?.[0]?.description || result?.message

        throw new Error(detail || 'No fue posible guardar el usuario.')
      }

      setMessage(
        editingUserId
          ? 'Usuario actualizado correctamente.'
          : 'Usuario creado correctamente.'
      )

      setShowUserForm(false)
      setEditingUserId(null)
      setUserForm(emptyUserForm)

      await loadAdminData()
    } catch (err) {
      setError(err.message || 'Error al guardar el usuario.')
    } finally {
      setSavingUser(false)
    }
  }

  async function toggleUserStatus(selectedUser) {
    const isActive = !selectedUser.isActive

    const confirmed = window.confirm(
      isActive
        ? `¿Deseas activar la cuenta de ${selectedUser.fullName}?`
        : `¿Deseas desactivar la cuenta de ${selectedUser.fullName}?`
    )

    if (!confirmed) return

    setError('')
    setMessage('')

    try {
      const response = await fetch(
        `/api/admin/users/${selectedUser.id}/status`,
        {
          method: 'PATCH',
          headers: { 'Content-Type': 'application/json' },
          credentials: 'include',
          body: JSON.stringify({ isActive })
        }
      )

      if (!response.ok) {
        const result = await response.json().catch(() => null)
        throw new Error(
          typeof result === 'string'
            ? result
            : 'No fue posible cambiar el estado del usuario.'
        )
      }

      setMessage(
        isActive
          ? 'Usuario activado correctamente.'
          : 'Usuario desactivado correctamente.'
      )

      await loadAdminData()
    } catch (err) {
      setError(err.message)
    }
  }

  function handleManagedAreaChange(areaId, checked) {
    setUserForm(current => ({
      ...current,
      managedAreaIds: checked
        ? [...current.managedAreaIds, areaId]
        : current.managedAreaIds.filter(id => id !== areaId)
    }))
  }

  // Administración de áreas.
  function openCreateArea() {
    setEditingAreaId(null)
    setAreaForm(emptyAreaForm)
    setShowAreaForm(true)
    setShowUserForm(false)
    setError('')
    setMessage('')
  }

  function openEditArea(area) {
    setEditingAreaId(area.id)
    setAreaForm({
      name: area.name || '',
      description: area.description || ''
    })

    setShowAreaForm(true)
    setShowUserForm(false)
    setError('')
    setMessage('')
  }

  async function submitAreaForm(event) {
    event.preventDefault()

    if (!areaForm.name.trim()) {
      setError('El nombre del área es obligatorio.')
      return
    }

    setSavingArea(true)
    setError('')
    setMessage('')

    try {
      const response = await fetch(
        editingAreaId
          ? `/api/admin/areas/${editingAreaId}`
          : '/api/admin/areas',
        {
          method: editingAreaId ? 'PUT' : 'POST',
          headers: { 'Content-Type': 'application/json' },
          credentials: 'include',
          body: JSON.stringify({
            name: areaForm.name.trim(),
            description: areaForm.description.trim() || null
          })
        }
      )

      const result = await response.json().catch(() => null)

      if (!response.ok) {
        const detail = typeof result === 'string'
          ? result
          : result?.message

        throw new Error(detail || 'No fue posible guardar el área.')
      }

      setMessage(
        editingAreaId
          ? 'Área actualizada correctamente.'
          : 'Área creada correctamente.'
      )

      setShowAreaForm(false)
      setEditingAreaId(null)
      setAreaForm(emptyAreaForm)

      await loadAdminData()
    } catch (err) {
      setError(err.message || 'Error al guardar el área.')
    } finally {
      setSavingArea(false)
    }
  }

  async function handleUpload(event) {
    const file = event.target.files?.[0]
    if (!file) return

    setMessage('')
    setError('')

    const formData = new FormData()
    formData.append('file', file)

    setUploading(true)

    try {
      const response = await fetch('/api/files/upload', {
        method: 'POST',
        credentials: 'include',
        body: formData
      })

      const data = await response.json().catch(() => ({}))

      if (!response.ok) {
        throw new Error(
          data.message || 'No fue posible cargar el archivo.'
        )
      }

      setMessage('Archivo cargado correctamente.')
      setSearch('')
      setPage(1)

      await loadFiles()
    } catch (err) {
      setError(err.message || 'Error al cargar el archivo.')
    } finally {
      setUploading(false)
      event.target.value = ''
    }
  }

  async function handleDownload(file) {
    setError('')
    setMessage('')

    try {
      const response = await fetch(
        `/api/files/${file.id}/download`,
        { credentials: 'include' }
      )

      if (!response.ok) {
        throw new Error('No fue posible descargar el archivo.')
      }

      const blob = await response.blob()
      const url = window.URL.createObjectURL(blob)
      const link = document.createElement('a')

      link.href = url
      link.download = file.originalName
      document.body.appendChild(link)
      link.click()
      link.remove()

      window.URL.revokeObjectURL(url)
    } catch (err) {
      setError(err.message)
    }
  }

  async function handleDelete(file) {
    const confirmed = window.confirm(
      `¿Deseas eliminar el archivo "${file.originalName}"?`
    )

    if (!confirmed) return

    setError('')
    setMessage('')

    try {
      const response = await fetch(`/api/files/${file.id}`, {
        method: 'DELETE',
        credentials: 'include'
      })

      if (!response.ok) {
        throw new Error('No fue posible eliminar el archivo.')
      }

      setMessage('Archivo eliminado correctamente.')
      await loadFiles()
    } catch (err) {
      setError(err.message)
    }
  }

  async function handleLogout() {
    try {
      const response = await fetch('/api/auth/logout', {
        method: 'POST',
        credentials: 'include'
      })

      if (!response.ok) {
        setError('No fue posible cerrar la sesión.')
        return
      }

      setUser(null)
      setFiles([])
      setAdminUsers([])
      setAreas([])
      setAuditRecords([])
      setAuditAction('')
      setAuditPage(1)
      setAuditTotalPages(0)
      setAuditTotalRecords(0)
      setTotalItems(0)
      setTotalPages(0)
      setEmail('')
      setPassword('')
      setMessage('')
      setError('')
      setSearch('')
      setPage(1)
      setActiveSection('files')
    } catch {
      setError('No fue posible conectar con el servidor.')
    }
  }

  if (checkingSession) {
    return (
      <main className="login-page">
        <section className="login-card">
          <div className="brand">
            <img
              src="/admosa-logo.webp"
              alt="ADMOSA"
              className="brand-logo"
            />
          </div>

          <div className="login-heading">
            <h1>Verificando sesión</h1>
            <p>Espera un momento...</p>
          </div>
        </section>
      </main>
    )
  }

  if (!user) {
    return (
      <main className="login-page">
        <section className="login-card">
          <div className="brand">
            <img
              src="/admosa-logo.webp"
              alt="ADMOSA"
              className="brand-logo"
            />
          </div>

          <div className="login-heading">
            <h1>Bienvenido a ADMOSA</h1>
            <p>
              Ingresa tus credenciales para acceder a la plataforma de gestión documental.
            </p>
          </div>

          <form onSubmit={handleLogin}>
            <div className="form-group">
              <label htmlFor="email">Correo electrónico</label>
              <input
                id="email"
                type="email"
                placeholder="usuario@admosa.com"
                value={email}
                onChange={event => setEmail(event.target.value)}
                autoComplete="username"
                required
              />
            </div>

            <div className="form-group">
              <label htmlFor="password">Contraseña</label>
              <input
                id="password"
                type="password"
                placeholder="Ingresa tu contraseña"
                value={password}
                onChange={event => setPassword(event.target.value)}
                autoComplete="current-password"
                required
              />
            </div>

            {error && (
              <div className="error-message">{error}</div>
            )}

            <button
              type="submit"
              className="login-button"
              disabled={loading}
            >
              {loading ? 'Ingresando...' : 'Iniciar sesión'}
            </button>
          </form>

          <div className="login-footer">
            <strong>ADMOSA</strong>
            <span>Sistema de Gestión Documental</span>
          </div>
        </section>
      </main>
    )
  }

  const isAdmin = user.role === 'Admin'

  return (
    <main className="dashboard">
      <aside className="sidebar">
        <img
          src="/admosa-logo.webp"
          alt="ADMOSA"
          className="sidebar-logo"
        />

        <div className="sidebar-section">
          <span className="sidebar-label">MENÚ PRINCIPAL</span>

          <div
            className={`nav-item ${activeSection === 'files' ? 'active' : ''}`}
            onClick={() => {
              setActiveSection('files')
              setError('')
              setMessage('')
            }}
            style={{ cursor: 'pointer' }}
          >
            <span>▤</span>
            Mis archivos
          </div>

          {(isAdmin || user.role === 'Manager') && (
            <div
              className={`nav-item ${activeSection === 'audit' ? 'active' : ''}`}
              onClick={() => {
                setActiveSection('audit')
                setAuditPage(1)
                setError('')
                setMessage('')
              }}
              style={{ cursor: 'pointer' }}
            >
              <span>◷</span>
              Historial
            </div>
          )}

          {isAdmin && (
            <>
              <div
                className={`nav-item ${activeSection === 'users' ? 'active' : ''}`}
                onClick={openAdminUsers}
                style={{ cursor: 'pointer' }}
              >
                <span>♙</span>
                Usuarios
              </div>

              <div
                className={`nav-item ${activeSection === 'areas' ? 'active' : ''}`}
                onClick={openAdminAreas}
                style={{ cursor: 'pointer' }}
              >
                <span>▦</span>
                Áreas
              </div>
            </>
          )}
        </div>

        <div className="sidebar-bottom">
          <div className="sidebar-user">
            <div className="avatar">
              {user.fullName?.charAt(0)?.toUpperCase() || 'U'}
            </div>

            <div>
              <strong>{user.fullName}</strong>
              <span>{user.email}</span>
              <span>{user.role}</span>
            </div>
          </div>

          <button className="logout-button" onClick={handleLogout}>
            Cerrar sesión
          </button>
        </div>
      </aside>

      <section className="dashboard-content">
        <header className="dashboard-header">
          <div>
            <h1>Gestión Documental</h1>
            <p>Centraliza, consulta y administra tus documentos.</p>
          </div>

          <div className="user-badge">
            <div className="avatar">
              {user.fullName?.charAt(0)?.toUpperCase() || 'U'}
            </div>
            <span>{user.fullName}</span>
          </div>
        </header>

        <section className="dashboard-body">
          {error && (
            <div className="error-message">{error}</div>
          )}

          {message && (
            <div className="success-message">{message}</div>
          )}

          {/* DOCUMENTOS */}
          {activeSection === 'files' && (
            <>
              <div className="page-title">
                <div>
                  <h2>Mis archivos</h2>
                  <p>Documentos disponibles según tus permisos.</p>
                </div>

                <label className="upload-button">
                  {uploading ? 'Cargando...' : '+ Cargar archivo'}
                  <input
                    type="file"
                    hidden
                    disabled={uploading}
                    onChange={handleUpload}
                  />
                </label>
              </div>

              <div className="stats-grid">
                <div className="stat-card">
                  <span>Archivos disponibles</span>
                  <strong>{totalItems}</strong>
                  <small>Total de documentos visibles</small>
                </div>
              </div>

              <div className="files-card">
                <div className="files-toolbar">
                  <h3>Documentos</h3>

                  <input
                    type="search"
                    className="search-input"
                    placeholder="Buscar archivo..."
                    value={search}
                    onChange={event => {
                      setSearch(event.target.value)
                      setPage(1)
                    }}
                  />
                </div>

                <div className="table-container">
                  <table className="files-table">
                    <thead>
                      <tr>
                        <th>Nombre del archivo</th>
                        <th>Propietario</th>
                        <th>Tamaño</th>
                        <th>Fecha de carga</th>
                        <th>Acciones</th>
                      </tr>
                    </thead>

                    <tbody>
                      {loadingFiles ? (
                        <tr>
                          <td colSpan="5" className="empty-state">
                            Cargando documentos...
                          </td>
                        </tr>
                      ) : files.length === 0 ? (
                        <tr>
                          <td colSpan="5" className="empty-state">
                            No hay archivos disponibles.
                          </td>
                        </tr>
                      ) : (
                        files.map(file => (
                          <tr key={file.id}>
                            <td>
                              <div className="file-name">
                                <span className="file-icon">▤</span>
                                <span>{file.originalName}</span>
                              </div>
                            </td>

                            <td>{file.ownerName}</td>
                            <td>{formatSize(file.sizeBytes)}</td>
                            <td>{formatDate(file.uploadedAt)}</td>

                            <td>
                              <div className="file-actions">
                                <button
                                  className="action-download"
                                  title="Descargar"
                                  onClick={() => handleDownload(file)}
                                >
                                  ↓
                                </button>

                                <button
                                  className="action-delete"
                                  title="Eliminar"
                                  onClick={() => handleDelete(file)}
                                >
                                  ×
                                </button>
                              </div>
                            </td>
                          </tr>
                        ))
                      )}
                    </tbody>
                  </table>
                </div>

                <div className="pagination">
                  <span>
                    Página {page} de {totalPages || 1}
                  </span>

                  <div>
                    <button
                      disabled={page <= 1 || loadingFiles}
                      onClick={() => setPage(current => current - 1)}
                    >
                      Anterior
                    </button>

                    <button
                      disabled={page >= totalPages || loadingFiles}
                      onClick={() => setPage(current => current + 1)}
                    >
                      Siguiente
                    </button>
                  </div>
                </div>
              </div>
            </>
          )}

          {/* HISTORIAL DE AUDITORÍA */}
          {activeSection === 'audit' && (isAdmin || user.role === 'Manager') && (
            <>
              <div className="page-title">
                <div>
                  <h2>Historial de auditoría</h2>
                  <p>Consulta las actividades registradas según tu nivel de acceso.</p>
                </div>
              </div>

              <div className="stats-grid">
                <div className="stat-card">
                  <span>Eventos registrados</span>
                  <strong>{auditTotalRecords}</strong>
                  <small>Registros disponibles para tu rol</small>
                </div>
              </div>

              <div className="files-card">
                <div className="files-toolbar">
                  <h3>Actividad del sistema</h3>
                  <select
                    className="search-input"
                    value={auditAction}
                    onChange={event => {
                      setAuditAction(event.target.value)
                      setAuditPage(1)
                    }}
                    aria-label="Filtrar por acción"
                  >
                    {AUDIT_ACTIONS.map(action => (
                      <option key={action.value || 'all'} value={action.value}>
                        {action.label}
                      </option>
                    ))}
                  </select>
                </div>

                <div className="table-container">
                  <table className="files-table">
                    <thead>
                      <tr>
                        <th>Fecha y hora</th>
                        <th>Acción</th>
                        <th>Usuario</th>
                        <th>Archivo</th>
                        <th>Dirección IP</th>
                      </tr>
                    </thead>
                    <tbody>
                      {loadingAudit ? (
                        <tr>
                          <td colSpan="5" className="empty-state">
                            Cargando historial...
                          </td>
                        </tr>
                      ) : auditRecords.length === 0 ? (
                        <tr>
                          <td colSpan="5" className="empty-state">
                            No hay eventos para mostrar.
                          </td>
                        </tr>
                      ) : (
                        auditRecords.map(record => (
                          <tr key={record.id}>
                            <td>{formatDate(record.occurredAt)}</td>
                            <td>{auditActionLabel(record.action)}</td>
                            <td>{record.actorName || 'Usuario no disponible'}</td>
                            <td>{record.fileName || '—'}</td>
                            <td>{record.sourceIp || '—'}</td>
                          </tr>
                        ))
                      )}
                    </tbody>
                  </table>
                </div>

                <div className="pagination">
                  <span>
                    Página {auditPage} de {auditTotalPages || 1}
                  </span>
                  <div>
                    <button
                      disabled={auditPage <= 1 || loadingAudit}
                      onClick={() => setAuditPage(current => current - 1)}
                    >
                      Anterior
                    </button>
                    <button
                      disabled={auditPage >= auditTotalPages || loadingAudit}
                      onClick={() => setAuditPage(current => current + 1)}
                    >
                      Siguiente
                    </button>
                  </div>
                </div>
              </div>
            </>
          )}

          {/* ADMINISTRACIÓN DE USUARIOS */}
          {activeSection === 'users' && isAdmin && (
            <>
              <div className="page-title">
                <div>
                  <h2>Administración de usuarios</h2>
                  <p>Gestiona cuentas, roles y asignaciones de áreas.</p>
                </div>

                <button
                  className="upload-button"
                  onClick={openCreateUser}
                >
                  + Nuevo usuario
                </button>
              </div>

              <div className="stats-grid">
                <div className="stat-card">
                  <span>Usuarios registrados</span>
                  <strong>{adminUsers.length}</strong>
                  <small>
                    {adminUsers.filter(item => item.isActive).length} cuentas activas
                  </small>
                </div>
              </div>

              {showUserForm && (
                <div className="files-card" style={{ marginBottom: 24 }}>
                  <div className="files-toolbar">
                    <h3>
                      {editingUserId ? 'Editar usuario' : 'Crear usuario'}
                    </h3>

                    <button
                      type="button"
                      onClick={() => {
                        setShowUserForm(false)
                        setEditingUserId(null)
                        setUserForm(emptyUserForm)
                        setError('')
                      }}
                    >
                      Cancelar
                    </button>
                  </div>

                  <form
                    onSubmit={submitUserForm}
                    style={{ padding: 24 }}
                  >
                    <div style={{
                      display: 'grid',
                      gridTemplateColumns: 'repeat(auto-fit, minmax(240px, 1fr))',
                      gap: 18
                    }}>
                      <div className="form-group">
                        <label htmlFor="userFullName">Nombre completo</label>
                        <input
                          id="userFullName"
                          value={userForm.fullName}
                          onChange={event =>
                            updateUserField('fullName', event.target.value)
                          }
                          required
                        />
                      </div>

                      <div className="form-group">
                        <label htmlFor="userEmail">Correo electrónico</label>
                        <input
                          id="userEmail"
                          type="email"
                          value={userForm.email}
                          onChange={event =>
                            updateUserField('email', event.target.value)
                          }
                          required
                        />
                      </div>

                      {!editingUserId && (
                        <div className="form-group">
                          <label htmlFor="userPassword">Contraseña inicial</label>
                          <input
                            id="userPassword"
                            type="password"
                            value={userForm.password}
                            onChange={event =>
                              updateUserField('password', event.target.value)
                            }
                            autoComplete="new-password"
                            required
                          />
                        </div>
                      )}

                      <div className="form-group">
                        <label htmlFor="userRole">Rol</label>
                        <select
                          id="userRole"
                          value={userForm.role}
                          onChange={event => {
                            setUserForm(current => ({
                              ...current,
                              role: event.target.value,
                              areaId: '',
                              managedAreaIds: []
                            }))
                          }}
                          required
                        >
                          {ROLES.map(role => (
                            <option key={role.value} value={role.value}>
                              {role.label}
                            </option>
                          ))}
                        </select>
                      </div>
                    </div>

                    {(userForm.role === 'StandardUser' ||
                      userForm.role === 'AreaHead') && (
                      <div className="form-group" style={{ marginTop: 18 }}>
                        <label htmlFor="userArea">Área asignada</label>
                        <select
                          id="userArea"
                          value={userForm.areaId}
                          onChange={event =>
                            updateUserField('areaId', event.target.value)
                          }
                          required
                        >
                          <option value="">Selecciona un área</option>
                          {areas
                            .filter(area => area.isActive)
                            .map(area => (
                              <option key={area.id} value={area.id}>
                                {area.name}
                              </option>
                            ))}
                        </select>
                      </div>
                    )}

                    {userForm.role === 'Manager' && (
                      <div style={{ marginTop: 18 }}>
                        <label style={{ display: 'block', marginBottom: 12 }}>
                          Áreas administradas
                        </label>

                        {areas.filter(area => area.isActive).length === 0 ? (
                          <p>No hay áreas activas disponibles.</p>
                        ) : (
                          <div style={{
                            display: 'flex',
                            flexWrap: 'wrap',
                            gap: 16
                          }}>
                            {areas
                              .filter(area => area.isActive)
                              .map(area => (
                                <label
                                  key={area.id}
                                  style={{
                                    display: 'flex',
                                    alignItems: 'center',
                                    gap: 8
                                  }}
                                >
                                  <input
                                    type="checkbox"
                                    checked={userForm.managedAreaIds.includes(area.id)}
                                    onChange={event =>
                                      handleManagedAreaChange(
                                        area.id,
                                        event.target.checked
                                      )
                                    }
                                  />
                                  {area.name}
                                </label>
                              ))}
                          </div>
                        )}
                      </div>
                    )}

                    <div style={{
                      display: 'flex',
                      justifyContent: 'flex-end',
                      marginTop: 24
                    }}>
                      <button
                        type="submit"
                        className="login-button"
                        disabled={savingUser}
                      >
                        {savingUser
                          ? 'Guardando...'
                          : editingUserId
                            ? 'Guardar cambios'
                            : 'Crear usuario'}
                      </button>
                    </div>
                  </form>
                </div>
              )}

              <div className="files-card">
                <div className="files-toolbar">
                  <h3>Usuarios registrados</h3>
                </div>

                <div className="table-container">
                  <table className="files-table">
                    <thead>
                      <tr>
                        <th>Nombre</th>
                        <th>Correo</th>
                        <th>Rol</th>
                        <th>Área</th>
                        <th>Estado</th>
                        <th>Acciones</th>
                      </tr>
                    </thead>

                    <tbody>
                      {loadingUsers ? (
                        <tr>
                          <td colSpan="6" className="empty-state">
                            Cargando usuarios...
                          </td>
                        </tr>
                      ) : adminUsers.length === 0 ? (
                        <tr>
                          <td colSpan="6" className="empty-state">
                            No hay usuarios registrados.
                          </td>
                        </tr>
                      ) : (
                        adminUsers.map(item => {
                          const isCurrentUser = item.id === user.id

                          return (
                            <tr key={item.id}>
                              <td>{item.fullName}</td>
                              <td>{item.email}</td>
                              <td>
                                {ROLES.find(
                                  role => role.value === item.role
                                )?.label || item.role}
                              </td>
                              <td>{item.areaName || '—'}</td>
                              <td>
                                <span style={{
                                  color: item.isActive ? '#16834b' : '#c0392b',
                                  fontWeight: 600
                                }}>
                                  {item.isActive ? 'Activo' : 'Inactivo'}
                                </span>
                              </td>
                              <td>
                                <div className="file-actions">
                                  <button
                                    type="button"
                                    title="Editar usuario"
                                    onClick={() => openEditUser(item)}
                                  >
                                    ✎
                                  </button>

                                  <button
                                    type="button"
                                    title={
                                      isCurrentUser
                                        ? 'No puedes desactivar tu propia cuenta'
                                        : item.isActive
                                          ? 'Desactivar usuario'
                                          : 'Activar usuario'
                                    }
                                    disabled={isCurrentUser}
                                    onClick={() => toggleUserStatus(item)}
                                  >
                                    {item.isActive ? '×' : '✓'}
                                  </button>
                                </div>
                              </td>
                            </tr>
                          )
                        })
                      )}
                    </tbody>
                  </table>
                </div>
              </div>
            </>
          )}

          {/* ADMINISTRACIÓN DE ÁREAS */}
          {activeSection === 'areas' && isAdmin && (
            <>
              <div className="page-title">
                <div>
                  <h2>Administración de áreas</h2>
                  <p>Gestiona las áreas de la organización.</p>
                </div>

                <button
                  className="upload-button"
                  onClick={openCreateArea}
                >
                  + Nueva área
                </button>
              </div>

              <div className="stats-grid">
                <div className="stat-card">
                  <span>Áreas registradas</span>
                  <strong>{areas.length}</strong>
                  <small>
                    {areas.filter(area => area.isActive).length} áreas activas
                  </small>
                </div>
              </div>

              {showAreaForm && (
                <div className="files-card" style={{ marginBottom: 24 }}>
                  <div className="files-toolbar">
                    <h3>
                      {editingAreaId ? 'Editar área' : 'Crear área'}
                    </h3>

                    <button
                      type="button"
                      onClick={() => {
                        setShowAreaForm(false)
                        setEditingAreaId(null)
                        setAreaForm(emptyAreaForm)
                        setError('')
                      }}
                    >
                      Cancelar
                    </button>
                  </div>

                  <form
                    onSubmit={submitAreaForm}
                    style={{ padding: 24 }}
                  >
                    <div className="form-group">
                      <label htmlFor="areaName">Nombre del área</label>
                      <input
                        id="areaName"
                        value={areaForm.name}
                        onChange={event =>
                          setAreaForm(current => ({
                            ...current,
                            name: event.target.value
                          }))
                        }
                        placeholder="Ej. Recursos Humanos"
                        required
                      />
                    </div>

                    <div className="form-group" style={{ marginTop: 18 }}>
                      <label htmlFor="areaDescription">Descripción</label>
                      <textarea
                        id="areaDescription"
                        value={areaForm.description}
                        onChange={event =>
                          setAreaForm(current => ({
                            ...current,
                            description: event.target.value
                          }))
                        }
                        placeholder="Descripción del área (opcional)"
                        rows="3"
                      />
                    </div>

                    <div style={{
                      display: 'flex',
                      justifyContent: 'flex-end',
                      marginTop: 24
                    }}>
                      <button
                        type="submit"
                        className="login-button"
                        disabled={savingArea}
                      >
                        {savingArea
                          ? 'Guardando...'
                          : editingAreaId
                            ? 'Guardar cambios'
                            : 'Crear área'}
                      </button>
                    </div>
                  </form>
                </div>
              )}

              <div className="files-card">
                <div className="files-toolbar">
                  <h3>Áreas registradas</h3>
                </div>

                <div className="table-container">
                  <table className="files-table">
                    <thead>
                      <tr>
                        <th>Nombre</th>
                        <th>Descripción</th>
                        <th>Fecha de creación</th>
                        <th>Estado</th>
                        <th>Acciones</th>
                      </tr>
                    </thead>

                    <tbody>
                      {loadingAreas ? (
                        <tr>
                          <td colSpan="5" className="empty-state">
                            Cargando áreas...
                          </td>
                        </tr>
                      ) : areas.length === 0 ? (
                        <tr>
                          <td colSpan="5" className="empty-state">
                            No hay áreas registradas.
                          </td>
                        </tr>
                      ) : (
                        areas.map(area => (
                          <tr key={area.id}>
                            <td>{area.name}</td>
                            <td>{area.description || '—'}</td>
                            <td>{formatDate(area.createdAt)}</td>
                            <td>
                              <span style={{
                                color: area.isActive ? '#16834b' : '#c0392b',
                                fontWeight: 600
                              }}>
                                {area.isActive ? 'Activa' : 'Inactiva'}
                              </span>
                            </td>
                            <td>
                              <div className="file-actions">
                                <button
                                  type="button"
                                  title="Editar área"
                                  onClick={() => openEditArea(area)}
                                >
                                  ✎
                                </button>
                              </div>
                            </td>
                          </tr>
                        ))
                      )}
                    </tbody>
                  </table>
                </div>
              </div>
            </>
          )}
        </section>
      </section>
    </main>
  )
}

export default App
