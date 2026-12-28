vs_3_0
def c11, 0, 1, 0, 0
dcl_position v0
dcl_position o0
dcl_color1 o1
dp4 r0.x, v0, c8
dp4 r0.y, v0, c9
dp4 r0.z, v0, c10
nrm r1.xyz, -r0.xyz
mov r0.w, c11.x
loop aL, i0
add r2.xyz, -r0.xyz, c0[aL].xyz
nrm r3.xyz, r2.xyz
dp3_sat r1.w, r3.xyz, r1.xyz
add r0.w, r0.w, r1.w
endloop
mov o1, r0.w
mov o0.xyz, r0.xyz
mov o0.w, c11.y
