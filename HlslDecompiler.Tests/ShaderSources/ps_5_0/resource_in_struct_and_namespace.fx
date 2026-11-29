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
	float4 t0 = material_albedo.Sample(linearSampler, uv);
	return t0 * material.scale * Lighting_intensity;
}
