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
	float t1 = length(t0);
	float t2 = t1 * t1;
	float t3 = 1 / dot(attenuation, float3(t1 * t2, t2, t1));
	o.color = float4(t3 * sign(dot(t0 / t1, i.normal.xyz)), pow(saturate(t3), light.w), t1, 1);
	o.position = mul(i.position, worldViewProj);

	return o;
}
