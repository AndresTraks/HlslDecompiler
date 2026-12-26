vs_3_0
def c64, 3, 0, 1, 0
dcl_position v0
dcl_blendweight v1
dcl_blendindices v2
dcl_color v3
dcl_position o0
dcl_color o1
if b0
sge r0.x, -v1_abs.x, v1_abs.x
if_ge -v1_abs.x, v1_abs.x
mul r0.y, c64.x, v2.x
frc r0.z, r0.y
add r0.w, r0.y, -r0.z
slt r0.y, r0.y, -r0.y
slt r0.z, -r0.z, r0.z
mad r0.y, r0.y, r0.z, r0.w
mova a0.x, r0.y
dp4 r1.x, v0, c0[a0.x]
dp4 r1.y, v0, c1[a0.x]
dp4 r1.z, v0, c2[a0.x]
mul r1.xyz, r1.xyz, v1.xxx
mov r0.y, c64.z
else
if_ge -v1_abs.x, v1_abs.x
mov r1.xyz, c64.yyy
mov r0.z, c64.z
else
sge r0.z, -v1_abs.y, v1_abs.y
if_ge -v1_abs.y, v1_abs.y
mov r1.xyz, c64.yyy
else
mul r0.w, c64.x, v2.y
frc r2.x, r0.w
add r2.y, r0.w, -r2.x
slt r0.w, r0.w, -r0.w
slt r2.x, -r2.x, r2.x
mad r0.w, r0.w, r2.x, r2.y
mova a0.x, r0.w
dp4 r2.x, v0, c0[a0.x]
dp4 r2.y, v0, c1[a0.x]
dp4 r2.z, v0, c2[a0.x]
mul r1.xyz, r2.xyz, v1.yyy
endif
endif
add r0.x, r0.x, r0.z
slt r0.y, -r0.x, r0.x
endif
if_ne r0.y, -r0.y
mov r0.x, c64.z
else
sge r0.x, -v1_abs.z, v1_abs.z
if_ge -v1_abs.z, v1_abs.z
else
mul r0.y, c64.x, v2.z
frc r0.z, r0.y
add r0.w, r0.y, -r0.z
slt r0.y, r0.y, -r0.y
slt r0.z, -r0.z, r0.z
mad r0.y, r0.y, r0.z, r0.w
mova a0.x, r0.y
dp4 r2.x, v0, c0[a0.x]
dp4 r2.y, v0, c1[a0.x]
dp4 r2.z, v0, c2[a0.x]
mad r1.xyz, v1.zzz, r2.xyz, r1.xyz
endif
endif
if_ne r0.x, -r0.x
else
if_ge -v1_abs.w, v1_abs.w
else
mul r0.x, c64.x, v2.w
frc r0.y, r0.x
add r0.z, r0.x, -r0.y
slt r0.x, r0.x, -r0.x
slt r0.y, -r0.y, r0.y
mad r0.x, r0.x, r0.y, r0.z
mova a0.x, r0.x
dp4 r0.x, v0, c0[a0.x]
dp4 r0.y, v0, c1[a0.x]
dp4 r0.z, v0, c2[a0.x]
mad r1.xyz, v1.www, r0.xyz, r1.xyz
endif
endif
mov r1.w, c64.z
else
mov r1, v0
endif
dp4 o0.x, r1, c60
dp4 o0.y, r1, c61
dp4 o0.z, r1, c62
dp4 o0.w, r1, c63
mov o1, v3
