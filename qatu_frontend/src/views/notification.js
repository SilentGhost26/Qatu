import '../styles/components/notification.css';

let notice;
let messageElement;

/**
 * Displays a dismissible message using the single shared page notification.
 * @param {string} message Text to display without interpreting HTML.
 */
export function showNotification(message) {
    if (!notice) {
        notice = document.createElement('div');
        notice.className = 'qatu-notification';
        notice.setAttribute('role', 'alert');
        notice.hidden = true;
        messageElement = document.createElement('p');
        const dismissButton = document.createElement('button');
        dismissButton.type = 'button';
        dismissButton.className = 'qatu-notification__dismiss';
        dismissButton.setAttribute('aria-label', 'Dismiss notification');
        dismissButton.textContent = '×';
        dismissButton.addEventListener('click', () => {
            notice.hidden = true;
        });
        notice.append(messageElement, dismissButton);
        document.body.prepend(notice);
    }

    notice.hidden = false;
    messageElement.replaceChildren(document.createTextNode(message));
}

/**
 * Reports an action whose functionality is not available yet.
 */
export function showNotImplemented() {
    showNotification('Functionality not implemented yet');
}
