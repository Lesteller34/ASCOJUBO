// Cierre de sesión por inactividad (RNF-002), parte visible.
// El cierre real lo hace el servidor al vencer la cookie; este temporizador solo lleva al usuario
// a la pantalla de inicio de sesión para que no quede información a la vista en una computadora sin atender.
(function () {
    var body = document.body;
    var minutos = parseInt(body.getAttribute('data-minutos-inactividad') || '0', 10);
    var destino = body.getAttribute('data-url-expirada');
    if (!minutos || !destino) {
        return;
    }

    var temporizador;
    function reiniciar() {
        clearTimeout(temporizador);
        temporizador = setTimeout(function () {
            window.location.href = destino;
        }, minutos * 60 * 1000);
    }

    reiniciar();
})();

// Confirmación con ventana de Bootstrap para formularios con data-confirmar="mensaje".
(function () {
    var ventana = document.getElementById('modalConfirmar');
    if (!ventana || !window.bootstrap) {
        return;
    }

    var modal = new bootstrap.Modal(ventana);
    var pendiente = null;

    document.addEventListener('submit', function (e) {
        var formulario = e.target;
        if (!formulario.matches || !formulario.matches('form[data-confirmar]') || formulario.dataset.confirmado === '1') {
            return;
        }
        e.preventDefault();
        pendiente = formulario;
        ventana.querySelector('.modal-body').textContent = formulario.getAttribute('data-confirmar');
        modal.show();
    }, true);

    ventana.querySelector('[data-accion="aceptar"]').addEventListener('click', function () {
        if (pendiente) {
            pendiente.dataset.confirmado = '1';
            modal.hide();
            pendiente.submit();
        }
    });
})();

// Botón «Generar»: crea una contraseña temporal de 10 caracteres con letras y números
// y la escribe en los campos indicados en data-generar-contrasena="#campo1,#campo2".
(function () {
    var letras = 'abcdefghjkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ';
    var numeros = '23456789';
    var todos = letras + numeros;

    function azar(maximo) {
        var a = new Uint32Array(1);
        window.crypto.getRandomValues(a);
        return a[0] % maximo;
    }

    function generar() {
        var c = [letras[azar(letras.length)], numeros[azar(numeros.length)]];
        for (var i = 0; i < 8; i++) {
            c.push(todos[azar(todos.length)]);
        }
        for (var j = c.length - 1; j > 0; j--) {
            var k = azar(j + 1);
            var t = c[j]; c[j] = c[k]; c[k] = t;
        }
        return c.join('');
    }

    document.querySelectorAll('[data-generar-contrasena]').forEach(function (boton) {
        boton.addEventListener('click', function () {
            var valor = generar();
            boton.getAttribute('data-generar-contrasena').split(',').forEach(function (selector) {
                var campo = document.querySelector(selector.trim());
                if (campo) {
                    campo.type = 'text';
                    campo.value = valor;
                    campo.dispatchEvent(new Event('input', { bubbles: true }));
                }
            });
        });
    });
})();
