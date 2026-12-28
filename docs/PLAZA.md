# Plaza: a whole application

Plaza is a small social network. Both halves are C#, built by Sangre into native programs:

- `sample/plaza-server` is the server: about 190 lines. People sign up and sign in, post text and pictures,
  follow each other and like posts. It keeps everything in the ready store.
- `sample/plaza` is the window: about 300 lines. A sign-in page, the feed, a box to post, the people page.

![The feed](media/plaza.jpg)

## Run it

Three terminals, from the repo:

```bash
./sangre.sh build sample/plaza-server && ./out/plaza_server/plaza_server
```

```bash
./sample/plaza/seed.sh 8790
```

```bash
./sangre.sh build sample/plaza && ./out/plaza/plaza
```

`./sangre.sh app sample/plaza --name Plaza` makes `out/plaza/Plaza.app` instead, to open like any other app.

The second line is optional: it adds three people with posts and pictures, so the feed is not empty. Then press
**Create account** in the window. A second window, started the same way, is a second person: what one posts shows
in the other within four seconds.

`PLAZA_PORT` moves the server, `PLAZA_SERVER=http://host:8790` points a window at it, and `SANGRE_STORE` says
where the server keeps its data (default: the folder `store`).

## How it is made

| Need | What does it |
|---|---|
| Accounts | `Secret.Hash` and `Secret.Check` for passwords, `Secret.Token` for the sign-in, kept as `Secret.Digest` |
| Who is asking | `Http.Serve(port, Answer)` with `Answer(method, url, token, body)` |
| Data | `Store.Answer`, with an index on each field that is looked up |
| Pictures | `Files.ToBase64` up, `Files.FromBase64` down into `~/Library/Caches/Plaza`, then `v.Image` and `v.Avatar` |
| News without a click | `App.Run(..., Msg.Tick, 4000)` asks the server again every four seconds |

## What it does not do yet

- The password shows as it is typed: there is no hidden field yet.
- A picture is named by typing its path: there is no file dialog. One picture can be about 700 KB.
- The traffic is not encrypted, and the server answers one request at a time. Use it on one machine or a private
  network, not on the internet.
- The window waits while the server answers. On one network that is a few milliseconds.
- Nothing limits how often someone may try a password, and a sign-in never runs out.
- Each feed asks the store several times per post: fine for hundreds of posts, not for millions.
- It draws macOS windows only. There is no phone or browser version.
