float4x4 viewProj;
float4 waves[3];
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
	float2 r2;
	r0.xz = 0;
	r1.y = position.y;
	[loop]
	for (int i0 = 0; i0 < 3; i0++) {
		r2 = position.xz * waves[i0].xy;
		r0.w = r2.y + r2.x;
		r0.w = r0.w * waves[i0].z;
		r0.w = r0.w + time.x;
		r0.w = r0.w * 0.15915494 + 0.5;
		r0.w = frac(r0.w);
		r0.w = r0.w * 6.2831855 + -3.1415927;
		sincos(r0.w, r2.y, r2.x);
		r2 = r2.yx * waves[i0].ww;
		r1.y = r1.y + r2.x;
		r0.w = r2.y * waves[i0].z;
		r0.xz = r0.ww * -waves[i0].xy + r0.xz;
	}
	r1.xzw = position.xzx * float3(1, 1, 0) + float3(0, 0, 1);
	o.position.x = dot(r1, transpose(viewProj)[0]);
	o.position.y = dot(r1, transpose(viewProj)[1]);
	o.position.z = dot(r1, transpose(viewProj)[2]);
	o.position.w = dot(r1, transpose(viewProj)[3]);
	r0.y = 1;
	r0.w = dot(r0.xyz, r0.xyz);
	r0.w = rsqrt(r0.w);
	o.texcoord = r0.www * r0.xyz;

	return o;
}
