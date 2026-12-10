/**
 * @file Mobile app logic: sends the participant's position pseudonymously to ingestion-server
 * once the participant has given consent (ID-14), can be stopped at any time (ID-18),
 * and always shows whether the position is being shared right now (ID-22).
 * Positions are sent as often as the organiser has chosen for the event (ID-29),
 * and sharing stops by itself when the event ends (ID-21).
 *
 * The calls must follow contracts/openapi/ingestion-api.yaml (GET /events/{eventId}, POST /positions).
 * The page is opened with the event's ID in the URL: /?event=<eventId>
 */

/**
 * Pseudonymous session ID that follows the positions for as long as sharing is on (ID-16).
 * Generated randomly in the browser on consent and contains nothing about the person or the phone.
 * Only kept in memory; set to null when sharing stops (ID-18), so a new consent gives a new ID.
 * @type {string | null}
 */
let sessionId = null;

/**
 * The event's ID from the URL, or null if the link is missing it.
 * @type {string | null}
 */
const eventId = new URLSearchParams(window.location.search).get("event");

/** The consent button ("Jeg accepterer at dele min position"). @type {HTMLButtonElement} */
const button = document.getElementById("consent");

/** The stop button, shown instead of the consent button while sharing. @type {HTMLButtonElement} */
const stopButton = document.getElementById("stop");

/** The sharing indicator ("Deler position" / "Deler ikke", ID-22). @type {HTMLElement} */
const sharing = document.getElementById("sharing");

/** The line below the indicator that explains why. Read aloud by screen readers (aria-live). @type {HTMLElement} */
const status = document.getElementById("status");

/**
 * ID from setInterval while sharing; otherwise null.
 * @type {number | null}
 */
let timer = null;

/**
 * The event's end time in milliseconds since 1970 (as Date.now()) while sharing; otherwise null.
 * Sharing stops by itself when it is reached (ID-21).
 * @type {number | null}
 */
let endTime = null;

/**
 * ID from setTimeout for the end time while sharing; otherwise null.
 * @type {number | null}
 */
let endTimer = null;

/**
 * The longest wait for one end-time timer: one day. setTimeout cannot wait longer than
 * 2^31 ms (about 24.8 days) and runs at once if asked to, so a long event is waited for
 * one day at a time.
 * @type {number}
 */
const MAX_END_TIMER_MS = 24 * 60 * 60 * 1000;

/** Shown when sharing stops because the event has ended (ID-21). @type {string} */
const EVENT_ENDED_MESSAGE = "Eventet er slut. Delingen er stoppet.";

showSharing("off");

// Without an eventId the server cannot link the position to an event, so nothing is sent
if (!eventId) {
  button.disabled = true;
  status.textContent = "Linket mangler et event. Brug det link, du har fået af arrangøren.";
}

// The Geolocation API is only called here, after consent (ID-14)
button.addEventListener("click", async () => {
  if (!("geolocation" in navigator)) {
    status.textContent = "Din browser understøtter ikke positionsdeling.";
    return;
  }

  // Disabled while the event is fetched, so a double click does not start sharing twice
  button.disabled = true;
  showSharing("pending");
  status.textContent = "";

  const eventInfo = await fetchEventInfo();
  button.disabled = false;
  if (eventInfo === null) {
    showSharing("off");
    return;
  }

  // The server said the event has not ended, but the phone's clock may be ahead of the server's
  if (Date.now() >= eventInfo.endTime) {
    showSharing("off");
    status.textContent = EVENT_ENDED_MESSAGE;
    return;
  }

  sessionId = crypto.randomUUID();
  endTime = eventInfo.endTime;
  showStopButton(true);
  sendPosition();
  timer = setInterval(sendPosition, eventInfo.intervalMs);
  scheduleEndTimer();
});

/**
 * Fetches the event with GET /events/{eventId}, so positions are sent as often as the
 * organiser has chosen (ID-29) and sharing stops when the event ends (ID-21).
 * On failure the reason is shown in the status line.
 *
 * @returns {Promise<{intervalMs: number, endTime: number} | null>} the send interval in milliseconds
 *   and the end time in milliseconds since 1970, or null if sharing cannot start:
 *   404 when the event does not exist or has ended, and any other failure.
 */
async function fetchEventInfo() {
  try {
    const response = await fetch(`/events/${encodeURIComponent(eventId)}`);
    if (response.status === 404) {
      status.textContent = "Eventet findes ikke eller er afsluttet.";
      return null;
    }
    if (!response.ok) {
      status.textContent = "Der skete en fejl. Prøv at genindlæse siden.";
      return null;
    }
    const event = await response.json();
    const end = parseTime(event.endTime);
    if (Number.isNaN(end)) {
      // Without an end time sharing could not stop by itself (ID-21), so it does not start
      status.textContent = "Der skete en fejl. Prøv at genindlæse siden.";
      return null;
    }
    return { intervalMs: event.sendIntervalSeconds * 1000, endTime: end };
  } catch {
    // Network failure, or a body that is not JSON
    status.textContent = "Der skete en fejl. Prøv at genindlæse siden.";
    return null;
  }
}

/**
 * Reads an ISO 8601 time from the server. Java sends up to nine decimals of a second
 * (e.g. "2026-12-02T10:11:24.413632500Z"), but JavaScript only promises to read three,
 * and some browsers give NaN for more, so the extra decimals are cut off first.
 *
 * @param {string} text the time as ISO 8601 text.
 * @returns {number} milliseconds since 1970, or NaN if the text is not a time.
 */
function parseTime(text) {
  return Date.parse(String(text).replace(/(\.\d{3})\d+/, "$1"));
}

// Stop sharing withdraws consent (ID-18)
stopButton.addEventListener("click", () => stopSharing("Du har stoppet delingen."));

/**
 * Stops sharing immediately: no more positions are sent, and the session ID is deleted (ID-18).
 * Requests already under way are ignored when they return (see sendPosition).
 *
 * @param {string} message the reason, shown below the indicator.
 */
function stopSharing(message) {
  clearInterval(timer);
  timer = null;
  clearTimeout(endTimer);
  endTimer = null;
  endTime = null;
  sessionId = null;
  showStopButton(false);
  showSharing("off");
  status.textContent = message;
}

/**
 * @returns {boolean} true if sharing is on and the event's end time has been reached (ID-21).
 */
function eventHasEnded() {
  return endTime !== null && Date.now() >= endTime;
}

/**
 * Starts a timer that stops sharing exactly at the event's end time (ID-21), also between
 * two positions. Waits at most MAX_END_TIMER_MS at a time and then sets itself again,
 * because setTimeout cannot wait as long as a long event.
 * Phones may pause timers while the screen is off, so sendPosition checks the end time as well.
 */
function scheduleEndTimer() {
  const wait = Math.min(endTime - Date.now(), MAX_END_TIMER_MS);
  endTimer = setTimeout(() => {
    if (eventHasEnded()) {
      stopSharing(EVENT_ENDED_MESSAGE);
    } else if (endTime !== null) {
      scheduleEndTimer();
    }
  }, Math.max(wait, 0));
}

/**
 * Switches between the consent button and the stop button.
 * While sharing, the consent button is replaced by the stop button.
 *
 * @param {boolean} sharing true while sharing, so the stop button is shown; false shows the consent button again.
 */
function showStopButton(sharing) {
  button.hidden = sharing;
  stopButton.hidden = !sharing;
}

/**
 * Shows whether the position is being shared right now (ID-22).
 *
 * @param {"on" | "off" | "pending"} state "on" when the server has answered the latest position,
 *   also if it did not count it; "off" when sharing is stopped or no position could be read or
 *   sent; "pending" from consent until the first answer.
 */
function showSharing(state) {
  const texts = { on: "Deler position", off: "Deler ikke", pending: "Starter deling …" };
  sharing.textContent = texts[state];
  sharing.className = "sharing " + state;
}

/**
 * Gets the current position and sends it to ingestion-server with POST /positions.
 * Called once on consent and then once per the event's send interval (ID-29).
 *
 * Answers that arrive after sharing has stopped (or restarted with a new session ID) are ignored,
 * so a late answer cannot show "Deler position" after the participant has pressed stop.
 *
 * If the participant does not grant access to the position, sharing stops and the consent
 * button is shown again, so the participant can try again after granting access.
 *
 * If the event has ended, sharing stops instead and no position is read (ID-21). This is
 * the check to rely on: the end-time timer may have been paused while the screen was off.
 */
function sendPosition() {
  if (eventHasEnded()) {
    stopSharing(EVENT_ENDED_MESSAGE);
    return;
  }

  const session = sessionId;
  const stillSharing = () => session !== null && session === sessionId;

  navigator.geolocation.getCurrentPosition(
    (pos) => {
      if (!stillSharing()) return;
      fetch("/positions", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          sessionId: session,
          eventId,
          latitude: pos.coords.latitude,
          longitude: pos.coords.longitude,
          // Accuracy in metres, so imprecise positions can be filtered out (ID-40)
          accuracy: pos.coords.accuracy,
          timestamp: new Date(pos.timestamp).toISOString(),
        }),
      })
        .then((response) => {
          if (stillSharing()) showResponse(response);
        })
        .catch(() => {
          if (!stillSharing()) return;
          showSharing("off");
          status.textContent = "Kunne ikke sende din position. Prøver igen.";
        });
    },
    (error) => {
      if (!stillSharing()) return;
      if (error.code === error.PERMISSION_DENIED) {
        // Stop trying, so the user can press again after granting access
        stopSharing("Du har ikke givet adgang til din position.");
      } else {
        // No GPS fix or a timeout; it may work on the next attempt
        showSharing("off");
        status.textContent = "Kunne ikke finde din position. Prøver igen.";
      }
    },
    { enableHighAccuracy: true },
  );
}

/**
 * Shows the server's response in the indicator and the status line.
 * Any answer means the position reached the server, so the indicator says "Deler position"
 * even when the server does not count it (ID-22); the status line says why.
 * fetch only fails on network problems, so the server's status code must be checked here.
 * On errors the app keeps trying, so the position is counted again by itself, e.g. when the
 * participant walks into the event's area.
 *
 * - 2xx: the position was received.
 * - 422: the position is outside the event's area or time span, or the event is unknown (ID-41).
 * - 429: the app has sent too often (rate limiting, ID-28); the status line is not changed.
 *
 * @param {Response} response the response from POST /positions.
 */
function showResponse(response) {
  showSharing("on");
  if (response.ok) {
    status.textContent = "";
  } else if (response.status === 422) {
    status.textContent = "Du er uden for eventets område, eller eventet er ikke aktivt.";
  } else if (response.status === 429) {
    // The app sent slightly too often; it is not the user's fault, so nothing else is changed
  } else {
    status.textContent = "Der skete en fejl. Prøv at genindlæse siden.";
  }
}
