float4x4 worldViewProjection;
float4 wind;

struct VS_IN
{
	float4 position : POSITION;
	float4 texcoord : TEXCOORD;
	float4 texcoord1 : TEXCOORD1;
};

struct VS_OUT
{
	float4 position : POSITION;
	float2 texcoord : TEXCOORD;
	float fog : FOG;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float t0 = cos(0.5 * (i.texcoord1.x + wind.w)) * sin(i.texcoord1.x + wind.w) * wind.z * i.texcoord.y;
	float2 t1 = i.position.xz + i.texcoord1.yz + t0 * wind.xy;
	o.position = mul(float4(t1.x, i.position.y, t1.y, i.position.w), worldViewProjection);
	o.texcoord = i.texcoord.xy;
	o.fog = saturate(-i.texcoord1.w * length(float3(t1.x, i.position.y, t1.y)) + 1);

	return o;
}
