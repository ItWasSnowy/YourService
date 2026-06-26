// Основной JavaScript файл для системы учета ремонта техники

document.addEventListener('DOMContentLoaded', function() {
    // Инициализация
    initializeAnimations();
    initializeDragAndDrop();
    initializeTooltips();
    initializeFormValidation();
});

// Анимации при загрузке
function initializeAnimations() {
    // Анимация появления карточек
    const cards = document.querySelectorAll('.equipment-card');
    cards.forEach((card, index) => {
        card.style.opacity = '0';
        card.style.transform = 'translateY(20px)';
        
        setTimeout(() => {
            card.style.transition = 'all 0.3s ease-out';
            card.style.opacity = '1';
            card.style.transform = 'translateY(0)';
        }, index * 100);
    });

    // Анимация колонок
    const columns = document.querySelectorAll('.kanban-column');
    columns.forEach((column, index) => {
        column.style.opacity = '0';
        column.style.transform = 'translateX(-20px)';
        
        setTimeout(() => {
            column.style.transition = 'all 0.4s ease-out';
            column.style.opacity = '1';
            column.style.transform = 'translateX(0)';
        }, index * 150);
    });
}

// Drag and Drop функциональность
function initializeDragAndDrop() {
    const cards = document.querySelectorAll('.equipment-card');
    const columns = document.querySelectorAll('.kanban-column');

    cards.forEach(card => {
        card.draggable = true;
        
        card.addEventListener('dragstart', handleDragStart);
        card.addEventListener('dragend', handleDragEnd);
    });

    columns.forEach(column => {
        column.addEventListener('dragover', handleDragOver);
        column.addEventListener('drop', handleDrop);
        column.addEventListener('dragenter', handleDragEnter);
        column.addEventListener('dragleave', handleDragLeave);
    });
}

let draggedElement = null;

function handleDragStart(e) {
    draggedElement = this;
    this.style.opacity = '0.5';
    this.style.transform = 'rotate(5deg)';
}

function handleDragEnd(e) {
    this.style.opacity = '1';
    this.style.transform = 'rotate(0deg)';
    draggedElement = null;
}

function handleDragOver(e) {
    e.preventDefault();
}

function handleDragEnter(e) {
    e.preventDefault();
    this.classList.add('drag-over');
}

function handleDragLeave(e) {
    this.classList.remove('drag-over');
}

function handleDrop(e) {
    e.preventDefault();
    this.classList.remove('drag-over');
    
    if (draggedElement && this !== draggedElement.closest('.kanban-column')) {
        const newStatus = parseInt(this.dataset.status);
        const equipmentId = parseInt(draggedElement.dataset.id);
        
        // Обновляем статус через AJAX
        updateEquipmentStatus(equipmentId, newStatus);
    }
}

// Обновление статуса техники
function updateEquipmentStatus(id, status) {
    const formData = new URLSearchParams();
    formData.append('id', id);
    formData.append('status', status);
    
    // Получаем токен CSRF
    const token = document.querySelector('input[name="__RequestVerificationToken"]');
    if (token) {
        formData.append('__RequestVerificationToken', token.value);
    }

    fetch('/Equipment/UpdateStatus', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/x-www-form-urlencoded',
        },
        body: formData
    })
    .then(response => response.json())
    .then(data => {
        if (data.success) {
            showNotification('Статус успешно обновлен', 'success');
            // Перезагружаем страницу для обновления данных
            setTimeout(() => {
                window.location.reload();
            }, 1000);
        } else {
            showNotification('Ошибка: ' + data.message, 'error');
        }
    })
    .catch(error => {
        console.error('Error:', error);
        showNotification('Произошла ошибка при обновлении статуса', 'error');
    });
}

// Уведомления
function showNotification(message, type = 'info') {
    const notification = document.createElement('div');
    notification.className = `notification notification-${type}`;
    notification.innerHTML = `
        <div class="notification-content">
            <i class="fas fa-${type === 'success' ? 'check-circle' : type === 'error' ? 'exclamation-circle' : 'info-circle'}"></i>
            <span>${message}</span>
        </div>
    `;
    
    // Стили для уведомления
    notification.style.cssText = `
        position: fixed;
        top: 20px;
        right: 20px;
        background: ${type === 'success' ? '#10b981' : type === 'error' ? '#ef4444' : '#06b6d4'};
        color: white;
        padding: 16px 20px;
        border-radius: 8px;
        box-shadow: 0 10px 25px rgba(0,0,0,0.1);
        z-index: 10000;
        transform: translateX(100%);
        transition: transform 0.3s ease-out;
        max-width: 400px;
        font-weight: 500;
    `;
    
    notification.querySelector('.notification-content').style.cssText = `
        display: flex;
        align-items: center;
        gap: 12px;
    `;
    
    document.body.appendChild(notification);
    
    // Анимация появления
    setTimeout(() => {
        notification.style.transform = 'translateX(0)';
    }, 100);
    
    // Автоматическое скрытие
    setTimeout(() => {
        notification.style.transform = 'translateX(100%)';
        setTimeout(() => {
            if (notification.parentNode) {
                notification.parentNode.removeChild(notification);
            }
        }, 300);
    }, 4000);
}

// Инициализация подсказок
function initializeTooltips() {
    const elementsWithTooltips = document.querySelectorAll('[title]');
    
    elementsWithTooltips.forEach(element => {
        element.addEventListener('mouseenter', showTooltip);
        element.addEventListener('mouseleave', hideTooltip);
    });
}

function showTooltip(e) {
    const tooltip = document.createElement('div');
    tooltip.className = 'tooltip';
    tooltip.textContent = this.getAttribute('title');
    tooltip.style.cssText = `
        position: absolute;
        background: #1e293b;
        color: white;
        padding: 8px 12px;
        border-radius: 6px;
        font-size: 12px;
        z-index: 1000;
        pointer-events: none;
        white-space: nowrap;
        box-shadow: 0 4px 6px rgba(0,0,0,0.1);
    `;
    
    document.body.appendChild(tooltip);
    
    const rect = this.getBoundingClientRect();
    tooltip.style.left = rect.left + rect.width / 2 - tooltip.offsetWidth / 2 + 'px';
    tooltip.style.top = rect.top - tooltip.offsetHeight - 8 + 'px';
    
    this.tooltip = tooltip;
    this.removeAttribute('title');
}

function hideTooltip(e) {
    if (this.tooltip) {
        this.tooltip.remove();
        this.tooltip = null;
    }
}

// Валидация форм
function initializeFormValidation() {
    const forms = document.querySelectorAll('form');
    
    forms.forEach(form => {
        form.addEventListener('submit', function(e) {
            const requiredFields = this.querySelectorAll('[required]');
            let isValid = true;
            
            requiredFields.forEach(field => {
                if (!field.value.trim()) {
                    field.classList.add('error');
                    isValid = false;
                } else {
                    field.classList.remove('error');
                }
            });
            
            if (!isValid) {
                e.preventDefault();
                showNotification('Пожалуйста, заполните все обязательные поля', 'error');
            }
        });
    });
}

// Дополнительные стили для интерактивности
const additionalStyles = `
    .drag-over {
        background-color: #f0f9ff !important;
        border: 2px dashed #2563eb !important;
    }
    
    .equipment-card.dragging {
        transform: rotate(5deg) scale(1.05);
        box-shadow: 0 20px 40px rgba(0,0,0,0.2);
        z-index: 1000;
    }
    
    .form-control.error {
        border-color: #ef4444;
        box-shadow: 0 0 0 3px rgba(239, 68, 68, 0.1);
    }
    
    .notification {
        animation: slideInRight 0.3s ease-out;
    }
    
    @keyframes slideInRight {
        from {
            transform: translateX(100%);
            opacity: 0;
        }
        to {
            transform: translateX(0);
            opacity: 1;
        }
    }
    
    .tooltip::after {
        content: '';
        position: absolute;
        top: 100%;
        left: 50%;
        margin-left: -5px;
        border-width: 5px;
        border-style: solid;
        border-color: #1e293b transparent transparent transparent;
    }
`;

// Добавляем дополнительные стили
const styleSheet = document.createElement('style');
styleSheet.textContent = additionalStyles;
document.head.appendChild(styleSheet);

// Функция для обновления статуса (глобальная для использования в HTML)
window.updateStatus = function(id, status) {
    updateEquipmentStatus(id, status);
};

// Экспорт функций для использования в других скриптах
window.RepairSystem = {
    updateStatus: updateEquipmentStatus,
    showNotification: showNotification
};

