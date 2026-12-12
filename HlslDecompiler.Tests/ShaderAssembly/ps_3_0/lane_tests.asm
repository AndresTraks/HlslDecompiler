ps_3_0
def c1, 0, 0.5, 1, 0
dcl_texcoord v0.xyz
dcl_color v1
dcl_texcoord1 v2.xy
mov_sat r0.xyz, v1.xyz
mul r0.x, r0.y, r0.x
mul r0.x, r0.z, r0.x
cmp oC0.w, -r0.x, c1.x, v1.w
max r0.xyz, v0.xyz, c1.xxx
dp3 r0.w, r0.xyz, r0.xyz
mul r1.xyz, c0.xyz, v1.xyz
mul r0.xyz, r0.xyz, r1.xyz
cmp r0.xyz, -r0.www, r1.xyz, r0.xyz
max r1.xy, v2.xy, c1.xx
dp2add r0.w, r1.xy, r1.xy, c1.xx
cmp r0.w, -r0.w, c1.y, c1.z
mul oC0.xyz, r0.www, r0.xyz
