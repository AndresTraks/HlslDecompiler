vs_2_0
def c76, 765.005859, 1, 0, 0
dcl_position v0
dcl_blendindices v1
dcl_blendweight v2
dcl_texcoord v3
mul r0.xy, v1.zy, c76.xx
mova a0.xy, r0.yx
dp4 r0.x, c4[a0.x], v0
dp4 r0.y, c5[a0.x], v0
dp4 r0.z, c6[a0.x], v0
mul r0.xyz, r0.xyz, v2.yyy
dp4 r1.x, c4[a0.y], v0
dp4 r1.y, c5[a0.y], v0
dp4 r1.z, c6[a0.y], v0
mad r0.xyz, r1.xyz, v2.xxx, r0.xyz
mov r0.w, c76.y
dp4 oPos.x, r0, c0
dp4 oPos.y, r0, c1
dp4 oPos.z, r0, c2
dp4 oPos.w, r0, c3
mov oT0.xy, v3.xy
