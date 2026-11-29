struct Material
{
	float scale;
};

float Lighting_intensity;
Material material;

SamplerState linearSampler;
Texture2D material_albedo;

float4 main(float2 uv : UV) : SV_Target
{
	float4 o;

	float4 r0;
	r0 = material_albedo.Sample(linearSampler, uv.xy);
	r0 = r0 * material.scale;
	o = r0 * Lighting_intensity;

	return o;
}
