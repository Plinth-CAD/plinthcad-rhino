# Works with MCP4Rhino

| | MCP4Rhino | Plinth for Rhino |
|---|---|---|
| What it does | Lets an AI assistant drive Rhino and Grasshopper on your machine | Sends a Rhino model to Plinth |
| Where it runs | Entirely local | Local plugin; talks to Plinth only when you run Send |
| Install | Separate package | Separate package |

They are independent: install either, or both. An assistant can build or edit a model through MCP4Rhino, and you can then send the result to Plinth with the `PlinthSend` command (once it ships).

Neither package requires the other, and neither changes the other's behavior. This plugin adds no tools to MCP4Rhino and sends no messages through it.
