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

	float3 t0 = normalize(eyePos - i.position.xyz);
	float3 t1 = normalize(t0 + lightDir);
	o.sv_position = mul(i.position, worldViewProj);
	o.texcoord = lit(dot(i.normal, lightDir), dot(i.normal, t1), shininess);

	return o;
}
