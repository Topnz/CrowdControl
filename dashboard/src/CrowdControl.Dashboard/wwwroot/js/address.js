// Changes the address bar without navigating (DataModeAddress: ?feed=… after every navigation).
// history.state is kept, since Blazor keeps its own navigation state there.
window.ccReplaceAddress = function (address) {
    if (window.location.href !== address) {
        window.history.replaceState(window.history.state, "", address);
    }
};
