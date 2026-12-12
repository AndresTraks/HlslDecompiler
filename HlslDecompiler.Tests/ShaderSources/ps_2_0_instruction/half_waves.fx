float4 tint;
float time;

half4 main(half3 texcoord : TEXCOORD) : COLOR
{
	half4 o;

	float4 r0;
	float3 r1;
	half2 r2;
	r0.w = 4;
	r0.xyz = texcoord.xyz * r0.www + time.xxx;
	r0.xyz = r0.xyz * 0.15915494 + 0.25;
	r0.xyz = frac(r0.xyz);
	r0.xyz = r0.xyz * 6.2831855 + -3.1415927;
	r0.xyz = r0.xyz * r0.xyz;
	r1 = r0.xyz * -2.523985E-07 + 2.47609E-05;
	r1 = r0.xyz * r1.xyz + -0.0013888397;
	r1 = r0.xyz * r1.xyz + 0.04166664;
	r1 = r0.xyz * r1.xyz + -0.5;
	r0.xyz = half3(r0.xyz * r1.xyz + 1);
	r0.xyz = half3(r0.xyz * tint.xyz);
	r1.x = half(texcoord.z * 0.15915494 + 0.5);
	r1.x = half(frac(r1.x));
	r1.x = half(r1.x * 6.2831855 + -3.1415927);
	sincos(r1.x, r2.y, r2.x);
	r1.x = half(1 / r2.x);
	r0.w = half(r1.x * r2.y);
	o = r0;

	return o;
}
