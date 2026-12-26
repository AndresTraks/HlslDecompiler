ps_2_0
def c1, 0, 0, 0, 0
dcl t0
dp3 r0.w, t0.xyz, t0.xyz
rsq r0.x, r0.w
rcp r0.x, r0.x
add r0, r0.x, -c0.x
cmp r1.w, r0.w, t0.w, c1.x
texkill r0
mov r1.xyz, t0.xyz
mov oC0, r1
