ps_3_0
def c2, -2, 0, 1, 0
dcl_normal v0.xyz
dcl_texcoord v1.xyz
dcl_color v2.xyz
add r0.xyz, c1.xyz, -v1.xyz
dp3 r0.x, -r0.xyz, v0.xyz
dp3 r0.y, v0.xyz, v0.xyz
rsq r0.y, r0.y
mul r1.xyz, r0.yyy, v0.xyz
mul r1.xyz, r1.xyz, c2.xxx
cmp r0.xzw, r0.xxx, r1.xyz, c2.yyy
mad r0.xyz, v0.xyz, r0.yyy, r0.xzw
dp3_sat r0.x, r0.xyz, -c0.xyz
mul oC0.xyz, r0.xxx, v2.xyz
mov oC0.w, c2.z
