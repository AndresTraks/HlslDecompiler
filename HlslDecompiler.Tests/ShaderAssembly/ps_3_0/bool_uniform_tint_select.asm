ps_3_0
def c3, 1, 0, 0, 0
dcl_texcoord v0.xy
dcl vFace
dcl_2d s0
texld r0, v0.xy, s0
mul r1, r0, c0
cmp r0, -c1.x, r0, r1
add r1.xyz, -r0.xyz, c3.xxx
cmp r0.xyz, vFace, r0.xyz, r1.xyz
mov oC0.w, r0.w
log r1.x, r0.x
log r1.y, r0.y
log r1.z, r0.z
mul r0.xyz, r1.xyz, c2.xxx
exp oC0.x, r0.x
exp oC0.y, r0.y
exp oC0.z, r0.z
