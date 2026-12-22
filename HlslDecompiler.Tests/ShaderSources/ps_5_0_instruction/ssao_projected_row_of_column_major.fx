cbuffer C : register(b0)
{
	float4 kernel[16];
	float radius;
	float4x4 proj;
};

SamplerState s;
Texture2D<float> depthTex;
Texture2D<float3> normalTex;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	int4 r1;
	float3 r2;
	r0.xyz = normalTex.Sample(s, i.texcoord.xy).xyz;
	r0.xyz = r0.xyz * float3(2, 2, 2) + float3(-1, -1, -1);
	r0.w = dot(r0.xyz, r0.xyz);
	r0.w = rsqrt(r0.w);
	r0.xyz = r0.www * r0.xyz;
	r0.w = 0;
	r1.x = 0;
	while (true) {
		r1.y = (r1.x >= 16) ? -1 : 0;
		if (r1.y != 0) break;
		r1.y = asint(dot(kernel[r1.x].xyz, r0.xyz));
		r1.y = (asfloat(r1.y) < 0) ? -1 : 0;
		r1.yzw = asint((r1.yyy != 0) ? -(kernel[r1.x].xyz) : kernel[r1.x].xyz);
		r1.yzw = asint(asfloat(r1.yzw) * radius + i.texcoord1.xyz);
		r2 = asfloat(r1.zzz) * transpose(proj)[1].xyw;
		r2 = transpose(proj)[0].xyw * asfloat(r1.yyy) + r2.xyz;
		r2 = transpose(proj)[2].xyw * asfloat(r1.www) + r2.xyz;
		r2 = r2.xyz + transpose(proj)[3].xyw;
		r1.yz = asint(r2.xy / r2.zz);
		r1.yz = asint(asfloat(r1.yz) * float2(0.5, -0.5) + float2(0.5, 0.5));
		r1.y = asint(depthTex.SampleLevel(s, asfloat(r1.yz), 0).x);
		r1.z = asint(asfloat(r1.w) + -0.0199999996);
		r1.z = (asfloat(r1.z) >= asfloat(r1.y)) ? -1 : 0;
		r1.z = r1.z & 1065353216;
		r1.y = asint(-(asfloat(r1.y)) + i.texcoord1.z);
		r1.y = asint(saturate(radius / abs(asfloat(r1.y))));
		r1.w = asint(asfloat(r1.y) * -2 + 3);
		r1.y = asint(asfloat(r1.y) * asfloat(r1.y));
		r1.y = asint(asfloat(r1.y) * asfloat(r1.w));
		r0.w = asfloat(r1.z) * asfloat(r1.y) + r0.w;
		r1.x = r1.x + 1;
	}
	o = -(r0.w) * float4(0.0625, 0.0625, 0.0625, 0.0625) + float4(1, 1, 1, 1);

	return o;
}
