ps_3_0
def c1, 0.5, 0, 0, 0
dcl_texcoord v0.xy
dcl_color v1
dcl_2d s0
texld r0, v0.xy, s0
add r1.x, -r0.w, c0.x
mul r0, r0, v1
cmp r0, r1.x, v1, r0
add r1.x, r0.w, -c0.y
mul r1.yzw, r0.xyz, c1.xxx
cmp oC0.xyz, r1.xxx, r0.xyz, r1.yzw
mov oC0.w, r0.w
