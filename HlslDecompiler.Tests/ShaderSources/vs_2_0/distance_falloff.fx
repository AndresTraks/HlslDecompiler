float4x4 worldViewProj;
float4 light;
float3 attenuation;

struct VS_IN
{
	float4 position : POSITION;
	float4 normal : NORMAL;
};

struct VS_OUT
{
	float4 color : COLOR;
	float4 position : POSITION;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float3 t0 = light.xyz - i.position.xyz;
	float t1 = length(t0) * length(t0);
	float t2 = 1 / dot(attenuation, float3(t1 * length(t0), t1, length(t0)));
	o.color = float4(t2 * sign(dot(normalize(t0), i.normal.xyz)), pow(saturate(t2), light.w), length(t0), 1);
	o.position = mul(i.position, worldViewProj);

	return o;
}
