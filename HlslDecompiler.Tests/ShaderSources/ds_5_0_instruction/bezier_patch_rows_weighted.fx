cbuffer Scene : register(b0)
{
	float4x4 viewProj;
};

static const float4 icb[4] =
{
	float4(1, 0, 0, 0),
	float4(0, 1, 0, 0),
	float4(0, 0, 1, 0),
	float4(0, 0, 0, 1),
};

struct DS_IN
{
	float3 position : POSITION;
};

struct DS_CONST
{
	float edges[4] : SV_TessFactor;
	float inside[2] : SV_InsideTessFactor;
};

[domain("quad")]
float4 main(DS_CONST constants, float2 sv_domainlocation : SV_DomainLocation, const OutputPatch<DS_IN, 16> patch) : SV_Position
{
	float4 o;

	int4 r0;
	float4 r1;
	int4 r2;
	int4 r3;
	float4 r4;
	float3 r5;
	r0.xy = asint(-(sv_domainlocation.xy) + float2(1, 1));
	r0.zw = asint(asfloat(r0.xy) * asfloat(r0.xy));
	r1.xy = sv_domainlocation.xy * float2(3, 3);
	r1.zw = r1.xy * sv_domainlocation.xy;
	r2.xy = asint(sv_domainlocation.xy * sv_domainlocation.xy);
	r2.zw = asint(asfloat(r0.xy) * asfloat(r0.zw));
	r0.zw = asint(asfloat(r0.zw) * r1.xy);
	r0.xy = asint(asfloat(r0.xy) * r1.zw);
	r1.xy = asfloat(r2.xy) * sv_domainlocation.xy;
	r3.x = r2.w;
	r3.yz = r0.wy;
	r3.w = asint(r1.y);
	r4.xyz = float3(0, 0, 0);
	r0.y = 0;
	while (true) {
		r0.w = (r0.y >= 4) ? -1 : 0;
		if (r0.w != 0) break;
		r0.w = r0.y << 2;
		r1.yzw = asfloat(r2.zzz) * patch[r0.w].position.xyz;
		r0.w = asint(dot(asfloat(r3), icb[r0.y]));
		r1.yzw = r1.yzw * asfloat(r0.www) + r4.xyz;
		r2.xyw = r0.yyy * int3(4, 4, 4) + int3(1, 2, 3);
		r5 = asfloat(r0.zzz) * patch[r2.x].position.xyz;
		r1.yzw = r5.xyz * asfloat(r0.www) + r1.yzw;
		r5 = asfloat(r0.xxx) * patch[r2.y].position.xyz;
		r1.yzw = r5.xyz * asfloat(r0.www) + r1.yzw;
		r2.xyw = asint(r1.xxx * patch[r2.w].position.xyz);
		r4.xyz = asfloat(r2.xyw) * asfloat(r0.www) + r1.yzw;
		r0.y = r0.y + 1;
	}
	r4.w = 1;
	o.x = dot(r4, transpose(viewProj)[0]);
	o.y = dot(r4, transpose(viewProj)[1]);
	o.z = dot(r4, transpose(viewProj)[2]);
	o.w = dot(r4, transpose(viewProj)[3]);

	return o;
}
