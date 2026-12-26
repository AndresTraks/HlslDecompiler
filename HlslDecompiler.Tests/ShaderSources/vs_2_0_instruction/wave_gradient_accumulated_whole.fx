float4x4 wvp;
float4 waves[4];
float time;

struct VS_OUT
{
	float4 position : POSITION;
	float3 texcoord : TEXCOORD;
};

VS_OUT main(float4 position : POSITION)
{
	VS_OUT o;

	float4 r0;
	float4 r1;
	r0.xyz = 0;
	[loop]
	for (int i0 = 0; i0 < 4; i0++) {
		r1.xy = position.xz * waves[i0].xy;
		r0.w = r1.y + r1.x;
		r1.w = waves[i0].w;
		r1.x = r1.w * time.x;
		r0.w = r0.w + r1.x;
		r0.w = r0.w * 0.15915494 + 0.5;
		r0.w = frac(r0.w);
		r0.w = r0.w * 6.2831855 + -3.1415927;
		sincos(r0.w, r1.y, r1.x);
		r1.xy = r1.yx * waves[i0].zz;
		r0.y = r0.y + r1.x;
		r0.xz = r1.yy * waves[i0].xy + r0.xz;
	}
	r1.y = r0.y + position.y;
	r1.xzw = position.xzx * float3(1, 1, 0) + float3(0, 0, 1);
	o.position.w = dot(r1, transpose(wvp)[3]);
	r0.xz = -r0.xz;
	r0.y = 1;
	r0.w = dot(r0.xyz, r0.xyz);
	r0.w = rsqrt(r0.w);
	o.texcoord = r0.www * r0.xyz;
	o.position.x = dot(r1, transpose(wvp)[0]);
	o.position.y = dot(r1, transpose(wvp)[1]);
	o.position.z = dot(r1, transpose(wvp)[2]);

	return o;
}
