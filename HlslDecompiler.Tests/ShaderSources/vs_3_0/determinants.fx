float4x4 world;
float4x4 viewProjection;
float3x3 normalMatrix;
row_major float3x3 basis;
float2x2 uvTransform;

struct VS_IN
{
	float4 position : POSITION;
	float4 normal : NORMAL;
	float4 texcoord : TEXCOORD;
};

struct VS_OUT
{
	float4 position : POSITION;
	float3 normal : NORMAL;
	float2 texcoord : TEXCOORD;
	float2 texcoord1 : TEXCOORD1;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float t0 = determinant(normalMatrix);
	o.position = mul(mul(i.position, world), viewProjection);
	o.normal = mul(i.normal.xyz, normalMatrix) / t0;
	o.texcoord = determinant(uvTransform) * mul(i.texcoord.xy, uvTransform);
	o.texcoord1 = float2(-2 * ((determinant((float3x3)world) < 0) ? 1 : 0) + 1, determinant(world) + determinant(basis));

	return o;
}
