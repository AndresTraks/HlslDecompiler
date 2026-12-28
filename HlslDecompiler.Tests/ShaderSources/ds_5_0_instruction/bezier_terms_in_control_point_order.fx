cbuffer C : register(b0)
{
	float4x4 viewProj;
};

struct DS_IN
{
	float3 position : POSITION;
};

struct DS_CONST
{
	float edges[2] : SV_TessFactor;
};

[domain("isoline")]
float4 main(DS_CONST constants, float2 sv_domainlocation : SV_DomainLocation, const OutputPatch<DS_IN, 4> patch) : SV_Position
{
	float4 o;

	float4 r0;
	float3 r1;
	r0.x = -(sv_domainlocation.x) + 1;
	r0.y = r0.x * 3;
	r0.z = r0.x * r0.y;
	r0.z = r0.z * sv_domainlocation.x;
	r1 = r0.zzz * patch[1].position.xyz;
	r0.z = r0.x * r0.x;
	r0.x = r0.x * r0.z;
	r0.xzw = r0.xxx * patch[0].position.xyz + r1.xyz;
	r1.x = sv_domainlocation.x * sv_domainlocation.x;
	r0.y = r0.y * r1.x;
	r1.x = r1.x * sv_domainlocation.x;
	r0.xyz = r0.yyy * patch[2].position.xyz + r0.xzw;
	r0.xyz = r1.xxx * patch[3].position.xyz + r0.xyz;
	r0.y = sv_domainlocation.y * 0.100000001 + r0.y;
	r0.w = 1;
	o.x = dot(r0, transpose(viewProj)[0]);
	o.y = dot(r0, transpose(viewProj)[1]);
	o.z = dot(r0, transpose(viewProj)[2]);
	o.w = dot(r0, transpose(viewProj)[3]);

	return o;
}
