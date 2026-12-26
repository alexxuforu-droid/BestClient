# Next experiments

1. **Explain empty server lists.** Count servers rejected by exclusions, seats, occupancy, ping and missing data in the existing scan. Show how many one filter change would unlock. Never relax exclusions.
2. **Detect wasted hops.** Measure time from launch request to confirmed server change. Track late acknowledgements and retries separately. Test with delayed and reordered log events before changing retry timing.
3. **Friends who can actually be joined.** Refresh presence on demand and distinguish joinable, full, private and unknown. Verify stale presence never starts a retry loop.
4. **Save a clip after a successful hop.** Let players opt into marking the existing replay buffer when a join is confirmed. Discard duplicate events and enforce a disk cap. Measure encoder and audio costs with replay enabled.
5. **Session comparison.** Compare two hunts by unique confirmed joins per minute, median wait, failed launches and time paused. Compute only when opened from local records.
6. **Laptop mode.** Pause decorative motion and defer discovery thumbnails while Roblox is foreground. Measure working set, CPU and frame pacing on a Windows 11 laptop during a 30-minute session.
