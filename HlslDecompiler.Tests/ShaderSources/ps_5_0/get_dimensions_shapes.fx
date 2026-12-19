uint mip;

Texture2DArray layers;
Texture3D volume;

float4 main(float4 texcoord : TEXCOORD) : SV_Target
{
	uint4 t0;
	volume.GetDimensions(mip, t0.x, t0.y, t0.z, t0.w);
	uint3 t1;
	layers.GetDimensions(t1.x, t1.y, t1.z);
	float4 t2 = (float4)t0;
	return float4(t2.xyz + (float3)t1, t2.w);
}
