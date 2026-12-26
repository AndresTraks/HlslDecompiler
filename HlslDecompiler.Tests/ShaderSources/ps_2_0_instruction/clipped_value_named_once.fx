float tol;

float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	r0.w = dot(texcoord.xyz, texcoord.xyz);
	r0.x = rsqrt(r0.w);
	r0.x = 1 / r0.x;
	r0 = r0.x + -tol.x;
	r1.w = (r0.w >= 0) ? texcoord.w : 0;
	clip(r0);
	r1.xyz = texcoord.xyz;
	o = r1;

	return o;
}
