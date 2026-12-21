// Glisser-déposer du tableau Kanban. Sans souris, les mêmes actions sont sur la page de la candidature.
const board = document.getElementById("board");
const closing = document.getElementById("closing");
const errorBox = document.getElementById("board-error");
const zones = document.querySelectorAll("[data-status]:not([data-status=''])");

if (board) {
    let dragged = null;

    const accepts = (zone) => dragged !== null
        && dragged.closest("[data-status]") !== zone
        && dragged.dataset.next.split(" ").includes(zone.dataset.status);

    const showError = (message) => {
        errorBox.textContent = message;
        errorBox.hidden = false;
    };

    board.addEventListener("dragstart", (event) => {
        dragged = event.target.closest("[data-id]");
        if (!dragged) return;

        event.dataTransfer.effectAllowed = "move";
        event.dataTransfer.setData("text/plain", dragged.dataset.id);

        // Chrome annule le glisser si la page change pendant l'événement : on attend le tour suivant.
        setTimeout(() => {
            if (!dragged) return;
            dragged.classList.add("dragging");
            zones.forEach((zone) => zone.classList.toggle("can-drop", accepts(zone)));
            closing.hidden = !closing.querySelector(".can-drop");
        });
    });

    board.addEventListener("dragend", () => {
        dragged?.classList.remove("dragging");
        zones.forEach((zone) => zone.classList.remove("can-drop", "over"));
        closing.hidden = true;
        dragged = null;
    });

    zones.forEach((zone) => {
        zone.addEventListener("dragover", (event) => {
            if (!accepts(zone)) return;
            event.preventDefault();
            zone.classList.add("over");
        });
        zone.addEventListener("dragleave", (event) => {
            if (!zone.contains(event.relatedTarget)) zone.classList.remove("over");
        });
        zone.addEventListener("drop", (event) => {
            if (!accepts(zone)) return;
            event.preventDefault();
            moveTo(dragged.dataset.id, zone.dataset.status);
        });
    });

    async function moveTo(id, status) {
        try {
            const response = await fetch(`/api/applications/${id}/status`, {
                method: "PATCH",
                headers: { "Content-Type": "application/json", "X-CSRF-TOKEN": board.dataset.token },
                body: JSON.stringify({ status }),
            });

            if (response.ok) {
                location.reload();
                return;
            }

            const problem = await response.json().catch(() => null);
            showError(problem?.detail ?? "Le statut n'a pas été modifié. Rechargez la page et réessayez.");
        } catch {
            showError("Le serveur ne répond pas. Vérifiez votre connexion et réessayez.");
        }
    }
}
