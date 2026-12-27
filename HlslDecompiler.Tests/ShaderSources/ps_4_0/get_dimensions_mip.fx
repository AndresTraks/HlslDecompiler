uint mip;

Texture2D tex;

float4 main(float4 texcoord : TEXCOORD) : SV_Target
{
	uint3 t0;
	tex.GetDimensions(mip, t0.x, t0.y, t0.z);
	return tex.Load(int3((uint2)(512 * texcoord.xy) % t0.xy, min(t0.z - 1, mip)));
}
