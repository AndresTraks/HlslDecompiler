vs_3_0
dcl_position v0
dcl_blendweight v1
dcl_position o0
dp4 r0.x, v0, c8
dp4 r0.y, v0, c9
dp4 r0.z, v0, c10
dp4 r0.w, v0, c11
mul r0, r0, v1.y
dp4 r1.x, v0, c4
dp4 r1.y, v0, c5
dp4 r1.z, v0, c6
dp4 r1.w, v0, c7
mad r0, r1, v1.x, r0
dp4 r1.x, v0, c12
dp4 r1.y, v0, c13
dp4 r1.z, v0, c14
dp4 r1.w, v0, c15
mad r0, r1, v1.z, r0
dp4 r1.x, v0, c16
dp4 r1.y, v0, c17
dp4 r1.z, v0, c18
dp4 r1.w, v0, c19
mad r0, r1, v1.w, r0
dp4 o0.x, r0, c0
dp4 o0.y, r0, c1
dp4 o0.z, r0, c2
dp4 o0.w, r0, c3
