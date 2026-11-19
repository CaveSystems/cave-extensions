namespace Cave;

/// <summary>Gets a callback to deliver information about the state of a long running progress.</summary>
/// <param name="sender">The source of the progress event.</param>
/// <param name="e">A <see cref="StreamProgressEventArgs"/> that contains the event data.</param>
public delegate void StreamProgressCallback(object sender, StreamProgressEventArgs e);
