# Data folder instructions

Follow these instructions when working with files under `Data/`.

- Use only fictional bug reports.
- Each TSV row must contain exactly two fields separated by one tab. Put one label first and one bug report second. Keep the bug report on a single line.
- Use `urgent` or `normal` as the label, in lowercase.
- Keep training and evaluation data in separate TSV files. Use training data to fit the model and hold evaluation data out for measuring its performance. A bug report may appear in only one split.
