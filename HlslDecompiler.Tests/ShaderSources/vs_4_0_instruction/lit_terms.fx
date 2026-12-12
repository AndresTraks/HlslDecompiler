float4x4 worldViewProj;
float3 lightDir;
float3 eyePos;
float shininess;

struct VS_IN
{
	float4 position : POSITION;
	float3 normal : NORMAL;
};

struct VS_OUT
{
	float4 sv_position : SV_Position;
	float4 texcoord : TEXCOORD;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	int4 r0;
	o.sv_position.x = dot(i.position, transpose(worldViewProj)[0]);
	o.sv_position.y = dot(i.position, transpose(worldViewProj)[1]);
	o.sv_position.z = dot(i.position, transpose(worldViewProj)[2]);
	o.sv_position.w = dot(i.position, transpose(worldViewProj)[3]);
	r0.xyz = asint(-(i.position.xyz) + eyePos.xyz);
	r0.w = asint(dot(asfloat(r0.xyz), asfloat(r0.xyz)));
	r0.w = asint(rsqrt(asfloat(r0.w)));
	r0.xyz = asint(asfloat(r0.xyz) * asfloat(r0.www) + lightDir.xyz);
	r0.w = asint(dot(asfloat(r0.xyz), asfloat(r0.xyz)));
	r0.w = asint(rsqrt(asfloat(r0.w)));
	r0.xyz = asint(asfloat(r0.www) * asfloat(r0.xyz));
	r0.x = asint(dot(i.normal.xyz, asfloat(r0.xyz)));
	r0.y = asint(log2(asfloat(r0.x)));
	r0.y = asint(asfloat(r0.y) * shininess);
	r0.y = asint(exp2(asfloat(r0.y)));
	r0.z = asint(dot(i.normal.xyz, lightDir.xyz));
	r0.xw = (asfloat(r0.xz) >= float2(0, 0)) ? -1 : 0;
	o.texcoord.y = max(asfloat(r0.z), 0);
	r0.x = r0.w & r0.x;
	o.texcoord.z = asfloat(r0.y & r0.x);
	o.texcoord.xw = float2(1, 1);

	return o;
}
