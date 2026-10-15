import bpy
from pathlib import Path

LOG=Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_Rig/mcp_startup.txt')
def start_bridge():
    try:
        if 'blender_mcp' not in bpy.context.preferences.addons:
            bpy.ops.preferences.addon_enable(module='blender_mcp')
        server=getattr(bpy.types,'blendermcp_server',None)
        if not server or not server.running:
            bpy.ops.blendermcp.start_server()
        server=getattr(bpy.types,'blendermcp_server',None)
        LOG.write_text('MCP_READY' if server and server.running else 'MCP_NOT_RUNNING',encoding='utf-8')
    except Exception as exc:
        LOG.write_text(repr(exc),encoding='utf-8')
    return None
bpy.app.timers.register(start_bridge,first_interval=1.0)
