#include <metal_stdlib>
#include <metal_math>
#include <metal_texture>
using namespace metal;

#line 90 "core"
struct vertexOutput_0
{
    float4 output_0 [[position]];
};


#line 8 "Sdf.slang"
struct DrawUniforms_0
{
    float4 inv0_0;
    float4 inv1_0;
    float4 rect_0;
    float4 radii_0;
    float4 colorA_0;
    float4 colorB_0;
    float4 gradient_0;
    float4 flags_0;
    float4 clipRect_0;
    float4 clipRadii_0;
};


#line 1084 "core"
struct KernelContext_0
{
    DrawUniforms_0 constant* u_0;
    texture2d<float, access::sample> coverageTexture_0;
    texture2d<float, access::sample> colorTexture_0;
    sampler textureSampler_0;
};


#line 139 "Sdf.slang"
[[vertex]] vertexOutput_0 fullscreen_vertex(uint vid_0 [[vertex_id]], DrawUniforms_0 constant* u_1 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_1 [[texture(0)]], texture2d<float, access::sample> colorTexture_1 [[texture(1)]], sampler textureSampler_1 [[sampler(0)]])
{

#line 139
    thread KernelContext_0 kernelContext_0;

#line 139
    (&kernelContext_0)->u_0 = u_1;

#line 139
    (&kernelContext_0)->coverageTexture_0 = coverageTexture_1;

#line 139
    (&kernelContext_0)->colorTexture_0 = colorTexture_1;

#line 139
    (&kernelContext_0)->textureSampler_0 = textureSampler_1;


    array<float2, int(3)> positions_0 = { float2(-1.0f, -1.0f), float2(3.0f, -1.0f), float2(-1.0f, 3.0f) };

#line 142
    vertexOutput_0 _S1 = { float4(positions_0[vid_0], 0.0f, 1.0f) };
    return _S1;
}


#line 101
float sdAnnularSector_0(float2 p_0, float innerRadius_0, float outerRadius_0, float startAngle_0, float endAngle_0, float rounding_0)
{

    float rIn_0 = innerRadius_0 + rounding_0;
    float rOut_0 = outerRadius_0 - rounding_0;
    float mid_0 = (startAngle_0 + endAngle_0) / 2.0f;
    float half_0 = (endAngle_0 - startAngle_0) / 2.0f;

    float cosMid_0 = cos(mid_0);
    float sinMid_0 = sin(mid_0);
    float _S2 = p_0.x;

#line 111
    float _S3 = p_0.y;

#line 111
    float qx_0 = cosMid_0 * _S2 + sinMid_0 * _S3;
    float qy_0 = abs(- sinMid_0 * _S2 + cosMid_0 * _S3);
    float r_0 = sqrt(qx_0 * qx_0 + qy_0 * qy_0);

    float sinHalf_0 = sin(half_0);
    float cosHalf_0 = cos(half_0);
    float w_0 = qx_0 * sinHalf_0 - qy_0 * cosHalf_0;

#line 117
    float d_0;


    if(w_0 >= rounding_0)
    {

#line 120
        d_0 = max(max(rIn_0 - r_0, r_0 - rOut_0), rounding_0 - w_0);

#line 120
    }
    else
    {

#line 127
        float _S4 = rounding_0 * rounding_0;

#line 126
        float s_0 = clamp(qx_0 * cosHalf_0 + qy_0 * sinHalf_0, sqrt(max(rIn_0 * rIn_0 - _S4, 0.0f)), sqrt(max(rOut_0 * rOut_0 - _S4, 0.0f)));

#line 131
        float dx_0 = qx_0 - (s_0 * cosHalf_0 + rounding_0 * sinHalf_0);
        float dy_0 = qy_0 - (s_0 * sinHalf_0 - rounding_0 * cosHalf_0);

#line 132
        d_0 = sqrt(dx_0 * dx_0 + dy_0 * dy_0);

#line 120
    }

#line 135
    return d_0 - rounding_0;
}


#line 85
float sdRoundedRect_0(float2 p_1, float2 halfSize_0, float4 radii_1)
{

#line 85
    float r_1;


    if((p_1.x) >= 0.0f)
    {

#line 88
        if((p_1.y) >= 0.0f)
        {

#line 88
            r_1 = radii_1.z;

#line 88
        }
        else
        {

#line 88
            r_1 = radii_1.y;

#line 88
        }

#line 88
    }
    else
    {

#line 89
        if((p_1.y) >= 0.0f)
        {

#line 89
            r_1 = radii_1.w;

#line 89
        }
        else
        {

#line 89
            r_1 = radii_1.x;

#line 89
        }

#line 88
    }

    float2 q_0 = abs(p_1) - (halfSize_0 - float2(r_1) );


    return length(max(q_0, float2(0.0f) )) + min(max(q_0.x, q_0.y), 0.0f) - r_1;
}


#line 77
float4 gradientColor_0(float4 from_0, float4 to_0, float t_0, float premultiplied_0)
{
    if(premultiplied_0 < 0.5f)
    {

#line 79
        return mix(from_0, to_0, float4(t_0) );
    }

#line 80
    float _S5 = from_0.w;

#line 80
    float _S6 = to_0.w;

#line 80
    float4 mixed_0 = mix(float4(from_0.xyz * float3(_S5) , _S5), float4(to_0.xyz * float3(_S6) , _S6), float4(t_0) );
    float _S7 = mixed_0.w;

#line 81
    float4 _S8;

#line 81
    if(_S7 > 0.0f)
    {

#line 81
        _S8 = float4(mixed_0.xyz / float3(_S7) , _S7);

#line 81
    }
    else
    {

#line 81
        _S8 = float4(0.0f, 0.0f, 0.0f, 0.0f);

#line 81
    }

#line 81
    return _S8;
}


#line 81
struct pixelOutput_0
{
    float4 output_1 [[color(0)]];
};


#line 147
[[fragment]] pixelOutput_0 sdf_fragment(float4 position_0 [[position]], DrawUniforms_0 constant* u_2 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_2 [[texture(0)]], texture2d<float, access::sample> colorTexture_2 [[texture(1)]], sampler textureSampler_2 [[sampler(0)]])
{

#line 147
    thread KernelContext_0 kernelContext_1;

#line 147
    (&kernelContext_1)->u_0 = u_2;

#line 147
    (&kernelContext_1)->coverageTexture_0 = coverageTexture_2;

#line 147
    (&kernelContext_1)->colorTexture_0 = colorTexture_2;

#line 147
    (&kernelContext_1)->textureSampler_0 = textureSampler_2;


    float2 pixel_0 = position_0.xy;

    float _S9 = pixel_0.x;

#line 152
    float _S10 = pixel_0.y;

#line 152
    float _S11 = _S9 * u_2->inv0_0.x + _S10 * u_2->inv0_0.y + u_2->inv0_0.z;
    float _S12 = _S9 * u_2->inv1_0.x + _S10 * u_2->inv1_0.y + u_2->inv1_0.z;

#line 151
    float2 local_0 = float2(_S11, _S12);

#line 151
    bool _S13;

#line 157
    if((u_2->flags_0.x) > 2.5f)
    {

#line 157
        _S13 = (u_2->flags_0.x) < 3.5f;

#line 157
    }
    else
    {

#line 157
        _S13 = false;

#line 157
    }

#line 157
    float d_1;

#line 157
    if(_S13)
    {

#line 157
        d_1 = sdAnnularSector_0(local_0 - (&kernelContext_1)->u_0->rect_0.xy, (&kernelContext_1)->u_0->radii_0.x, (&kernelContext_1)->u_0->rect_0.z, (&kernelContext_1)->u_0->radii_0.y, (&kernelContext_1)->u_0->radii_0.z, (&kernelContext_1)->u_0->radii_0.w);

#line 157
    }
    else
    {



        float d_2 = sdRoundedRect_0(local_0 - (&kernelContext_1)->u_0->rect_0.xy, (&kernelContext_1)->u_0->rect_0.zw, (&kernelContext_1)->u_0->radii_0);
        if((u_2->flags_0.x) > 0.5f)
        {

#line 164
            _S13 = (u_2->flags_0.x) < 1.5f;

#line 164
        }
        else
        {

#line 164
            _S13 = false;

#line 164
        }

#line 164
        if(_S13)
        {

#line 164
            d_1 = abs(d_2) - u_2->inv1_0.w / 2.0f;

#line 164
        }
        else
        {

#line 164
            d_1 = d_2;

#line 164
        }

#line 157
    }

#line 169
    if((u_2->flags_0.x) > 1.5f)
    {

#line 169
        _S13 = (u_2->flags_0.x) < 2.5f;

#line 169
    }
    else
    {

#line 169
        _S13 = false;

#line 169
    }

#line 169
    float coverage_0;

#line 169
    if(_S13)
    {

        float sigma_0 = u_2->inv1_0.w * u_2->inv0_0.w / 2.0f;
        if(sigma_0 <= 0.0f)
        {

#line 173
            coverage_0 = clamp(0.5f - d_1 * u_2->inv0_0.w, 0.0f, 1.0f);

#line 173
        }
        else
        {



            float t_1 = clamp((d_1 * u_2->inv0_0.w + 1.5f * sigma_0) / (3.0f * sigma_0), 0.0f, 1.0f);

#line 179
            coverage_0 = 1.0f - t_1 * t_1 * (3.0f - 2.0f * t_1);

#line 173
        }

#line 169
    }
    else
    {

#line 169
        coverage_0 = clamp(0.5f - d_1 * u_2->inv0_0.w, 0.0f, 1.0f);

#line 169
    }

#line 187
    if(coverage_0 <= 0.0f)
    {

#line 187
        discard_fragment();

#line 187
    }



    if((u_2->flags_0.z) > 0.5f)
    {

        float coverage_1 = coverage_0 * clamp(0.5f - sdRoundedRect_0(pixel_0 - (&kernelContext_1)->u_0->clipRect_0.xy, (&kernelContext_1)->u_0->clipRect_0.zw, (&kernelContext_1)->u_0->clipRadii_0), 0.0f, 1.0f);
        if(coverage_1 <= 0.0f)
        {

#line 195
            discard_fragment();

#line 195
        }

#line 195
        coverage_0 = coverage_1;

#line 191
    }

#line 200
    float4 _S14 = (&kernelContext_1)->u_0->colorA_0;

#line 200
    float dx_1;

#line 200
    float4 srgb_0;
    if((u_2->flags_0.y) > 1.5f)
    {

        if(((&kernelContext_1)->u_0->gradient_0.z) <= 0.0f)
        {

#line 204
            dx_1 = 0.0f;

#line 204
        }
        else
        {

#line 204
            dx_1 = (_S11 - (&kernelContext_1)->u_0->gradient_0.x) / (&kernelContext_1)->u_0->gradient_0.z;

#line 204
        }

#line 204
        float dy_1;
        if(((&kernelContext_1)->u_0->gradient_0.w) <= 0.0f)
        {

#line 205
            dy_1 = 0.0f;

#line 205
        }
        else
        {

#line 205
            dy_1 = (_S12 - (&kernelContext_1)->u_0->gradient_0.y) / (&kernelContext_1)->u_0->gradient_0.w;

#line 205
        }

#line 205
        srgb_0 = gradientColor_0((&kernelContext_1)->u_0->colorA_0, (&kernelContext_1)->u_0->colorB_0, clamp(sqrt(dx_1 * dx_1 + dy_1 * dy_1), 0.0f, 1.0f), u_2->flags_0.w);

#line 201
    }
    else
    {

#line 209
        if((u_2->flags_0.y) > 0.5f)
        {
            float2 axis_0 = (&kernelContext_1)->u_0->gradient_0.zw - (&kernelContext_1)->u_0->gradient_0.xy;
            float len2_0 = dot(axis_0, axis_0);
            if(len2_0 <= 0.0f)
            {

#line 213
                dx_1 = 0.0f;

#line 213
            }
            else
            {

#line 213
                dx_1 = clamp(dot(local_0 - (&kernelContext_1)->u_0->gradient_0.xy, axis_0) / len2_0, 0.0f, 1.0f);

#line 213
            }

#line 213
            srgb_0 = gradientColor_0((&kernelContext_1)->u_0->colorA_0, (&kernelContext_1)->u_0->colorB_0, dx_1, u_2->flags_0.w);

#line 209
        }
        else
        {

#line 209
            srgb_0 = _S14;

#line 209
        }

#line 201
    }

#line 219
    float a_0 = srgb_0.w * coverage_0;

#line 219
    pixelOutput_0 _S15 = { float4(srgb_0.xyz * float3(a_0) , a_0) };
    return _S15;
}


#line 53
float srgbToLinear_0(float c_0)
{
    float _S16 = clamp(c_0, 0.0f, 1.0f);

#line 55
    float _S17;
    if(_S16 <= 0.04044999927282333f)
    {

#line 56
        _S17 = _S16 / 12.92000007629394531f;

#line 56
    }
    else
    {

#line 56
        _S17 = pow((_S16 + 0.05499999970197678f) / 1.0549999475479126f, 2.40000009536743164f);

#line 56
    }

#line 56
    return _S17;
}


#line 41
float linearToSrgb_0(float c_1)
{
    float _S18 = clamp(c_1, 0.0f, 1.0f);

#line 43
    float _S19;
    if(_S18 <= 0.00313080009073019f)
    {

#line 44
        _S19 = _S18 * 12.92000007629394531f;

#line 44
    }
    else
    {

#line 44
        _S19 = 1.0549999475479126f * pow(_S18, 0.4166666567325592f) - 0.05499999970197678f;

#line 44
    }

#line 44
    return _S19;
}


#line 64
float glyphCoverage_0(float coverage_2, float3 srgb_1)
{
    float src_0 = linearToSrgb_0(srgbToLinear_0(srgb_1.x) * 0.2125999927520752f + srgbToLinear_0(srgb_1.y) * 0.71520000696182251f + srgbToLinear_0(srgb_1.z) * 0.07220000028610229f);

    float dst_0 = 1.0f - src_0;
    float _S20 = src_0 - dst_0;

#line 69
    if((abs(_S20)) < 0.00390625f)
    {

#line 69
        return coverage_2;
    }
    return clamp((linearToSrgb_0(srgbToLinear_0(src_0) * coverage_2 + srgbToLinear_0(dst_0) * (1.0f - coverage_2)) - dst_0) / _S20, 0.0f, 1.0f);
}


#line 71
struct pixelOutput_1
{
    float4 output_2 [[color(0)]];
};


#line 227
[[fragment]] pixelOutput_1 textured_fragment(float4 position_1 [[position]], DrawUniforms_0 constant* u_3 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_3 [[texture(0)]], texture2d<float, access::sample> colorTexture_3 [[texture(1)]], sampler textureSampler_3 [[sampler(0)]])
{

#line 227
    thread KernelContext_0 kernelContext_2;

#line 227
    (&kernelContext_2)->u_0 = u_3;

#line 227
    (&kernelContext_2)->coverageTexture_0 = coverageTexture_3;

#line 227
    (&kernelContext_2)->colorTexture_0 = colorTexture_3;

#line 227
    (&kernelContext_2)->textureSampler_0 = textureSampler_3;

    float2 pixel_1 = position_1.xy;

    float _S21 = pixel_1.x;

#line 231
    float _S22 = pixel_1.y;

#line 231
    float _S23 = _S21 * u_3->inv0_0.x + _S22 * u_3->inv0_0.y + u_3->inv0_0.z;
    float _S24 = _S21 * u_3->inv1_0.x + _S22 * u_3->inv1_0.y + u_3->inv1_0.z;

#line 230
    float2 local_1 = float2(_S23, _S24);

#line 236
    float2 uv_0 = (local_1 - (u_3->rect_0.xy - u_3->rect_0.zw)) / (u_3->rect_0.zw * float2(2.0f) );
    float _S25 = uv_0.x;

#line 237
    bool _S26;

#line 237
    if(_S25 < 0.0f)
    {

#line 237
        _S26 = true;

#line 237
    }
    else
    {

#line 237
        _S26 = _S25 >= 1.0f;

#line 237
    }

#line 237
    if(_S26)
    {

#line 237
        _S26 = true;

#line 237
    }
    else
    {

#line 237
        _S26 = (uv_0.y) < 0.0f;

#line 237
    }

#line 237
    if(_S26)
    {

#line 237
        _S26 = true;

#line 237
    }
    else
    {

#line 237
        _S26 = (uv_0.y) >= 1.0f;

#line 237
    }

#line 237
    if(_S26)
    {

#line 237
        discard_fragment();

#line 237
    }



    int3 _S27 = int3(min(int((&kernelContext_2)->u_0->gradient_0.x) - int(1), int(_S25 * (&kernelContext_2)->u_0->gradient_0.x)), min(int((&kernelContext_2)->u_0->gradient_0.y) - int(1), int(uv_0.y * (&kernelContext_2)->u_0->gradient_0.y)), int(0));

#line 241
    float coverage_3 = (((&kernelContext_2)->coverageTexture_0).read(vec<uint,2>(((_S27)).xy), uint(((_S27)).z)).x);
    if(coverage_3 <= 0.0f)
    {

#line 242
        discard_fragment();

#line 242
    }

#line 249
    float4 _S28 = (&kernelContext_2)->u_0->colorA_0;

#line 249
    float coverage_4;

#line 249
    float4 srgb_2;
    if(((&kernelContext_2)->u_0->flags_0.y) > 1.5f)
    {

        if(((&kernelContext_2)->u_0->radii_0.z) <= 0.0f)
        {

#line 253
            coverage_4 = 0.0f;

#line 253
        }
        else
        {

#line 253
            coverage_4 = (_S23 - (&kernelContext_2)->u_0->radii_0.x) / (&kernelContext_2)->u_0->radii_0.z;

#line 253
        }

#line 253
        float dy_2;
        if(((&kernelContext_2)->u_0->radii_0.w) <= 0.0f)
        {

#line 254
            dy_2 = 0.0f;

#line 254
        }
        else
        {

#line 254
            dy_2 = (_S24 - (&kernelContext_2)->u_0->radii_0.y) / (&kernelContext_2)->u_0->radii_0.w;

#line 254
        }

#line 254
        srgb_2 = gradientColor_0((&kernelContext_2)->u_0->colorA_0, (&kernelContext_2)->u_0->colorB_0, clamp(sqrt(coverage_4 * coverage_4 + dy_2 * dy_2), 0.0f, 1.0f), (&kernelContext_2)->u_0->flags_0.w);

#line 250
    }
    else
    {

#line 258
        if(((&kernelContext_2)->u_0->flags_0.y) > 0.5f)
        {
            float2 axis_1 = (&kernelContext_2)->u_0->radii_0.zw - (&kernelContext_2)->u_0->radii_0.xy;
            float len2_1 = dot(axis_1, axis_1);
            if(len2_1 <= 0.0f)
            {

#line 262
                coverage_4 = 0.0f;

#line 262
            }
            else
            {

#line 262
                coverage_4 = clamp(dot(local_1 - (&kernelContext_2)->u_0->radii_0.xy, axis_1) / len2_1, 0.0f, 1.0f);

#line 262
            }

#line 262
            srgb_2 = gradientColor_0((&kernelContext_2)->u_0->colorA_0, (&kernelContext_2)->u_0->colorB_0, coverage_4, (&kernelContext_2)->u_0->flags_0.w);

#line 258
        }
        else
        {

#line 258
            srgb_2 = _S28;

#line 258
        }

#line 250
    }

#line 268
    if(((&kernelContext_2)->u_0->flags_0.x) > 0.5f)
    {

#line 268
        coverage_4 = glyphCoverage_0(coverage_3, srgb_2.xyz);

#line 268
    }
    else
    {

#line 268
        coverage_4 = coverage_3;

#line 268
    }

    if(((&kernelContext_2)->u_0->flags_0.z) > 0.5f)
    {

        float coverage_5 = coverage_4 * clamp(0.5f - sdRoundedRect_0(pixel_1 - (&kernelContext_2)->u_0->clipRect_0.xy, (&kernelContext_2)->u_0->clipRect_0.zw, (&kernelContext_2)->u_0->clipRadii_0), 0.0f, 1.0f);
        if(coverage_5 <= 0.0f)
        {

#line 274
            discard_fragment();

#line 274
        }

#line 274
        coverage_4 = coverage_5;

#line 270
    }

#line 277
    float a_1 = srgb_2.w * coverage_4;

#line 277
    pixelOutput_1 _S29 = { float4(srgb_2.xyz * float3(a_1) , a_1) };
    return _S29;
}


#line 278
struct pixelOutput_2
{
    float4 output_3 [[color(0)]];
};


#line 288
[[fragment]] pixelOutput_2 blur_down(float4 position_2 [[position]], DrawUniforms_0 constant* u_4 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_4 [[texture(0)]], texture2d<float, access::sample> colorTexture_4 [[texture(1)]], sampler textureSampler_4 [[sampler(0)]])
{

#line 288
    thread KernelContext_0 kernelContext_3;

#line 288
    (&kernelContext_3)->u_0 = u_4;

#line 288
    (&kernelContext_3)->coverageTexture_0 = coverageTexture_4;

#line 288
    (&kernelContext_3)->colorTexture_0 = colorTexture_4;

#line 288
    (&kernelContext_3)->textureSampler_0 = textureSampler_4;

    float2 uv_1 = position_2.xy / (u_4->rect_0.zw * float2(2.0f) );
    float2 half_1 = u_4->gradient_0.xy;

#line 296
    float2 _S30 = float2(half_1.x, - half_1.y);

#line 296
    pixelOutput_2 _S31 = { (((colorTexture_4).sample((textureSampler_4), (uv_1))) * float4(4.0f)  + ((colorTexture_4).sample((textureSampler_4), (uv_1 - half_1))) + ((colorTexture_4).sample((textureSampler_4), (uv_1 + half_1))) + ((colorTexture_4).sample((textureSampler_4), (uv_1 + _S30))) + ((colorTexture_4).sample((textureSampler_4), (uv_1 - _S30)))) / float4(8.0f)  };

    return _S31;
}


#line 298
struct pixelOutput_3
{
    float4 output_4 [[color(0)]];
};


#line 302
[[fragment]] pixelOutput_3 blur_up(float4 position_3 [[position]], DrawUniforms_0 constant* u_5 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_5 [[texture(0)]], texture2d<float, access::sample> colorTexture_5 [[texture(1)]], sampler textureSampler_5 [[sampler(0)]])
{

#line 302
    thread KernelContext_0 kernelContext_4;

#line 302
    (&kernelContext_4)->u_0 = u_5;

#line 302
    (&kernelContext_4)->coverageTexture_0 = coverageTexture_5;

#line 302
    (&kernelContext_4)->colorTexture_0 = colorTexture_5;

#line 302
    (&kernelContext_4)->textureSampler_0 = textureSampler_5;

    float2 uv_2 = position_3.xy / (u_5->rect_0.zw * float2(2.0f) );
    float2 half_2 = u_5->gradient_0.xy;

    float _S32 = half_2.x;

#line 307
    float _S33 = - _S32;
    float _S34 = half_2.y;

#line 308
    float4 _S35 = float4(2.0f) ;



    float _S36 = - _S34;

#line 312
    pixelOutput_3 _S37 = { (((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S33 * 2.0f, 0.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S33, _S34)))) * _S35 + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(0.0f, _S34 * 2.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S32, _S34)))) * _S35 + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S32 * 2.0f, 0.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S32, _S36)))) * _S35 + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(0.0f, _S36 * 2.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S33, _S36)))) * _S35) / float4(12.0f)  };


    return _S37;
}


#line 315
struct pixelOutput_4
{
    float4 output_5 [[color(0)]];
};


#line 325
[[fragment]] pixelOutput_4 layer_composite(float4 position_4 [[position]], DrawUniforms_0 constant* u_6 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_6 [[texture(0)]], texture2d<float, access::sample> colorTexture_6 [[texture(1)]], sampler textureSampler_6 [[sampler(0)]])
{

#line 325
    thread KernelContext_0 kernelContext_5;

#line 325
    (&kernelContext_5)->u_0 = u_6;

#line 325
    (&kernelContext_5)->coverageTexture_0 = coverageTexture_6;

#line 325
    (&kernelContext_5)->colorTexture_0 = colorTexture_6;

#line 325
    (&kernelContext_5)->textureSampler_0 = textureSampler_6;

    float2 pixel_2 = position_4.xy;

    float _S38 = pixel_2.x;

#line 329
    float _S39 = pixel_2.y;



    float2 uv_3 = (float2(_S38 * u_6->inv0_0.x + _S39 * u_6->inv0_0.y + u_6->inv0_0.z, _S38 * u_6->inv1_0.x + _S39 * u_6->inv1_0.y + u_6->inv1_0.z) - (u_6->rect_0.xy - u_6->rect_0.zw)) / (u_6->rect_0.zw * float2(2.0f) );
    float _S40 = uv_3.x;

#line 334
    bool _S41;

#line 334
    if(_S40 < 0.0f)
    {

#line 334
        _S41 = true;

#line 334
    }
    else
    {

#line 334
        _S41 = _S40 >= 1.0f;

#line 334
    }

#line 334
    if(_S41)
    {

#line 334
        _S41 = true;

#line 334
    }
    else
    {

#line 334
        _S41 = (uv_3.y) < 0.0f;

#line 334
    }

#line 334
    if(_S41)
    {

#line 334
        _S41 = true;

#line 334
    }
    else
    {

#line 334
        _S41 = (uv_3.y) >= 1.0f;

#line 334
    }

#line 334
    if(_S41)
    {

#line 334
        discard_fragment();

#line 334
    }



    int3 _S42 = int3(min(int((&kernelContext_5)->u_0->gradient_0.x) - int(1), int(_S40 * (&kernelContext_5)->u_0->gradient_0.x)), min(int((&kernelContext_5)->u_0->gradient_0.y) - int(1), int(uv_3.y * (&kernelContext_5)->u_0->gradient_0.y)), int(0));

#line 338
    float4 texel_0 = (((&kernelContext_5)->colorTexture_0).read(vec<uint,2>(((_S42)).xy), uint(((_S42)).z)));

    float alpha_0 = (&kernelContext_5)->u_0->colorA_0.w;

#line 340
    float alpha_1;
    if(((&kernelContext_5)->u_0->flags_0.z) > 0.5f)
    {

#line 341
        alpha_1 = alpha_0 * clamp(0.5f - sdRoundedRect_0(pixel_2 - (&kernelContext_5)->u_0->clipRect_0.xy, (&kernelContext_5)->u_0->clipRect_0.zw, (&kernelContext_5)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 341
    }
    else
    {

#line 341
        alpha_1 = alpha_0;

#line 341
    }

#line 346
    if(alpha_1 <= 0.0f)
    {

#line 346
        discard_fragment();

#line 346
    }

#line 346
    pixelOutput_4 _S43 = { texel_0 * float4(alpha_1)  };

    return _S43;
}


#line 47
float3 linearToSrgb3_0(float3 c_2)
{
    return float3(linearToSrgb_0(c_2.x), linearToSrgb_0(c_2.y), linearToSrgb_0(c_2.z));
}


#line 49
struct pixelOutput_5
{
    float4 output_6 [[color(0)]];
};


#line 356
[[fragment]] pixelOutput_5 textured_rgba_fragment(float4 position_5 [[position]], DrawUniforms_0 constant* u_7 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_7 [[texture(0)]], texture2d<float, access::sample> colorTexture_7 [[texture(1)]], sampler textureSampler_7 [[sampler(0)]])
{

#line 356
    thread KernelContext_0 kernelContext_6;

#line 356
    (&kernelContext_6)->u_0 = u_7;

#line 356
    (&kernelContext_6)->coverageTexture_0 = coverageTexture_7;

#line 356
    (&kernelContext_6)->colorTexture_0 = colorTexture_7;

#line 356
    (&kernelContext_6)->textureSampler_0 = textureSampler_7;

    float2 pixel_3 = position_5.xy;

    float _S44 = pixel_3.x;

#line 360
    float _S45 = pixel_3.y;



    float2 uv_4 = (float2(_S44 * u_7->inv0_0.x + _S45 * u_7->inv0_0.y + u_7->inv0_0.z, _S44 * u_7->inv1_0.x + _S45 * u_7->inv1_0.y + u_7->inv1_0.z) - (u_7->rect_0.xy - u_7->rect_0.zw)) / (u_7->rect_0.zw * float2(2.0f) );
    float _S46 = uv_4.x;

#line 365
    bool _S47;

#line 365
    if(_S46 < 0.0f)
    {

#line 365
        _S47 = true;

#line 365
    }
    else
    {

#line 365
        _S47 = _S46 >= 1.0f;

#line 365
    }

#line 365
    if(_S47)
    {

#line 365
        _S47 = true;

#line 365
    }
    else
    {

#line 365
        _S47 = (uv_4.y) < 0.0f;

#line 365
    }

#line 365
    if(_S47)
    {

#line 365
        _S47 = true;

#line 365
    }
    else
    {

#line 365
        _S47 = (uv_4.y) >= 1.0f;

#line 365
    }

#line 365
    if(_S47)
    {

#line 365
        discard_fragment();

#line 365
    }



    int3 _S48 = int3(min(int((&kernelContext_6)->u_0->gradient_0.x) - int(1), int(_S46 * (&kernelContext_6)->u_0->gradient_0.x)), min(int((&kernelContext_6)->u_0->gradient_0.y) - int(1), int(uv_4.y * (&kernelContext_6)->u_0->gradient_0.y)), int(0));

#line 369
    float4 texel_1 = (((&kernelContext_6)->colorTexture_0).read(vec<uint,2>(((_S48)).xy), uint(((_S48)).z)));

#line 369
    float coverage_6;


    if(((&kernelContext_6)->u_0->flags_0.z) > 0.5f)
    {

#line 372
        coverage_6 = clamp(0.5f - sdRoundedRect_0(pixel_3 - (&kernelContext_6)->u_0->clipRect_0.xy, (&kernelContext_6)->u_0->clipRect_0.zw, (&kernelContext_6)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 372
    }
    else
    {

#line 372
        coverage_6 = 1.0f;

#line 372
    }

#line 378
    float a_2 = texel_1.w * coverage_6;
    if(a_2 <= 0.0f)
    {

#line 379
        discard_fragment();

#line 379
    }

#line 379
    pixelOutput_5 _S49 = { float4(linearToSrgb3_0(texel_1.xyz) * float3(a_2) , a_2) };
    return _S49;
}


#line 387
float tileTexel_0(float offset_0, float period_0, float extent_0, float repeats_0, float size_0)
{

#line 387
    bool _S50;

    if(!(period_0 > 0.0f))
    {

#line 389
        _S50 = true;

#line 389
    }
    else
    {

#line 389
        _S50 = !(extent_0 > 0.0f);

#line 389
    }

#line 389
    if(_S50)
    {

#line 389
        _S50 = true;

#line 389
    }
    else
    {

#line 389
        _S50 = size_0 <= 0.0f;

#line 389
    }

#line 389
    if(_S50)
    {

#line 389
        return -1.0f;
    }

#line 390
    float cell_0 = floor(offset_0 / period_0);
    float within_0 = offset_0 - cell_0 * period_0;

#line 391
    float cell_1;

#line 391
    float within_1;


    if(within_0 < 0.0f)
    {

#line 394
        float within_2 = within_0 + period_0;

#line 394
        cell_1 = cell_0 - 1.0f;

#line 394
        within_1 = within_2;

#line 394
    }
    else
    {

#line 395
        if(within_0 >= period_0)
        {

#line 395
            float within_3 = within_0 - period_0;

#line 395
            cell_1 = cell_0 + 1.0f;

#line 395
            within_1 = within_3;

#line 395
        }
        else
        {

#line 395
            cell_1 = cell_0;

#line 395
            within_1 = within_0;

#line 395
        }

#line 394
    }

    if(repeats_0 < 0.5f)
    {

#line 396
        _S50 = cell_1 != 0.0f;

#line 396
    }
    else
    {

#line 396
        _S50 = false;

#line 396
    }

#line 396
    if(_S50)
    {

#line 396
        return -1.0f;
    }

#line 397
    if(within_1 >= extent_0)
    {

#line 397
        _S50 = extent_0 < period_0;

#line 397
    }
    else
    {

#line 397
        _S50 = false;

#line 397
    }

#line 397
    if(_S50)
    {

#line 397
        return -1.0f;
    }

#line 398
    return min(within_1 / extent_0, 1.0f) * size_0;
}


#line 407
int tileIndex_0(int index_0, int size_1, float wraps_0)
{
    if(wraps_0 < 0.5f)
    {

#line 409
        return clamp(index_0, int(0), size_1 - int(1));
    }

#line 409
    int _S51;
    if(index_0 < int(0))
    {

#line 410
        int _S52 = size_1 - int(1);

#line 410
        int _S53 = (int(-1) - index_0) % size_1;

#line 410
        _S51 = _S52 - _S53;

#line 410
    }
    else
    {

#line 410
        int _S54 = index_0 % size_1;

#line 410
        _S51 = _S54;

#line 410
    }

#line 410
    return _S51;
}


float4 tileTexelPremultiplied_0(int x_0, int y_0, KernelContext_0 thread* kernelContext_7)
{
    int3 _S55 = int3(x_0, y_0, int(0));

#line 416
    float4 texel_2 = ((kernelContext_7->colorTexture_0).read(vec<uint,2>(((_S55)).xy), uint(((_S55)).z)));
    float _S56 = texel_2.w;

#line 417
    return float4(texel_2.xyz * float3(_S56) , _S56);
}


#line 417
struct pixelOutput_6
{
    float4 output_7 [[color(0)]];
};


#line 429
[[fragment]] pixelOutput_6 tiled_rgba_fragment(float4 position_6 [[position]], DrawUniforms_0 constant* u_8 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_8 [[texture(0)]], texture2d<float, access::sample> colorTexture_8 [[texture(1)]], sampler textureSampler_8 [[sampler(0)]])
{

#line 429
    thread KernelContext_0 kernelContext_8;

#line 429
    (&kernelContext_8)->u_0 = u_8;

#line 429
    (&kernelContext_8)->coverageTexture_0 = coverageTexture_8;

#line 429
    (&kernelContext_8)->colorTexture_0 = colorTexture_8;

#line 429
    (&kernelContext_8)->textureSampler_0 = textureSampler_8;

    float2 pixel_4 = position_6.xy;

    float _S57 = pixel_4.x;

#line 433
    float _S58 = pixel_4.y;

#line 433
    float _S59 = _S57 * u_8->inv0_0.x + _S58 * u_8->inv0_0.y + u_8->inv0_0.z;
    float _S60 = _S57 * u_8->inv1_0.x + _S58 * u_8->inv1_0.y + u_8->inv1_0.z;



    float2 inside_0 = (float2(_S59, _S60) - (u_8->rect_0.xy - u_8->rect_0.zw)) / (u_8->rect_0.zw * float2(2.0f) );
    float _S61 = inside_0.x;

#line 439
    bool _S62;

#line 439
    if(_S61 < 0.0f)
    {

#line 439
        _S62 = true;

#line 439
    }
    else
    {

#line 439
        _S62 = _S61 >= 1.0f;

#line 439
    }

#line 439
    if(_S62)
    {

#line 439
        _S62 = true;

#line 439
    }
    else
    {

#line 439
        _S62 = (inside_0.y) < 0.0f;

#line 439
    }

#line 439
    if(_S62)
    {

#line 439
        _S62 = true;

#line 439
    }
    else
    {

#line 439
        _S62 = (inside_0.y) >= 1.0f;

#line 439
    }

#line 439
    if(_S62)
    {

#line 439
        discard_fragment();

#line 439
    }

    float x_1 = tileTexel_0(_S59 - (&kernelContext_8)->u_0->radii_0.x, (&kernelContext_8)->u_0->radii_0.z, (&kernelContext_8)->u_0->colorA_0.x, (&kernelContext_8)->u_0->colorB_0.x, (&kernelContext_8)->u_0->gradient_0.x);
    if(x_1 < 0.0f)
    {

#line 442
        discard_fragment();

#line 442
    }
    float y_1 = tileTexel_0(_S60 - (&kernelContext_8)->u_0->radii_0.y, (&kernelContext_8)->u_0->radii_0.w, (&kernelContext_8)->u_0->colorA_0.y, (&kernelContext_8)->u_0->colorB_0.y, (&kernelContext_8)->u_0->gradient_0.y);
    if(y_1 < 0.0f)
    {

#line 444
        discard_fragment();

#line 444
    }

    int width_0 = int((&kernelContext_8)->u_0->gradient_0.x);
    int height_0 = int((&kernelContext_8)->u_0->gradient_0.y);
    float fx_0 = x_1 - 0.5f;
    float fy_0 = y_1 - 0.5f;
    float x0_0 = floor(fx_0);
    float y0_0 = floor(fy_0);
    float ax_0 = fx_0 - x0_0;
    float ay_0 = fy_0 - y0_0;
    int _S63 = int(x0_0);

#line 454
    int left_0 = tileIndex_0(_S63, width_0, (&kernelContext_8)->u_0->colorB_0.z);
    int right_0 = tileIndex_0(_S63 + int(1), width_0, (&kernelContext_8)->u_0->colorB_0.z);
    int _S64 = int(y0_0);

#line 456
    int top_0 = tileIndex_0(_S64, height_0, (&kernelContext_8)->u_0->colorB_0.w);
    int bottom_0 = tileIndex_0(_S64 + int(1), height_0, (&kernelContext_8)->u_0->colorB_0.w);

#line 457
    float4 _S65 = tileTexelPremultiplied_0(left_0, top_0, &kernelContext_8);

#line 457
    float4 _S66 = tileTexelPremultiplied_0(right_0, top_0, &kernelContext_8);
    float4 _S67 = float4(ax_0) ;

#line 458
    float4 above_0 = mix(_S65, _S66, _S67);

#line 458
    float4 _S68 = tileTexelPremultiplied_0(left_0, bottom_0, &kernelContext_8);

#line 458
    float4 _S69 = tileTexelPremultiplied_0(right_0, bottom_0, &kernelContext_8);

    float4 filtered_0 = mix(above_0, mix(_S68, _S69, _S67), float4(ay_0) );

    float coverage_7 = (&kernelContext_8)->u_0->colorA_0.w;

#line 462
    float coverage_8;
    if(((&kernelContext_8)->u_0->flags_0.z) > 0.5f)
    {

#line 463
        coverage_8 = coverage_7 * clamp(0.5f - sdRoundedRect_0(pixel_4 - (&kernelContext_8)->u_0->clipRect_0.xy, (&kernelContext_8)->u_0->clipRect_0.zw, (&kernelContext_8)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 463
    }
    else
    {

#line 463
        coverage_8 = coverage_7;

#line 463
    }

#line 469
    float _S70 = filtered_0.w;

#line 469
    if(_S70 <= 0.0f)
    {

#line 469
        discard_fragment();

#line 469
    }

#line 469
    float3 _S71 = float3(_S70) ;


    float4 result_0 = float4(linearToSrgb3_0(filtered_0.xyz / _S71) * _S71, _S70) * float4(coverage_8) ;
    if((result_0.w) <= 0.0f)
    {

#line 473
        discard_fragment();

#line 473
    }

#line 473
    pixelOutput_6 _S72 = { result_0 };
    return _S72;
}


#line 486
float maskParameter_0(float2 local_2, KernelContext_0 thread* kernelContext_9)
{

#line 486
    float dx_2;

    if((kernelContext_9->u_0->flags_0.y) > 1.5f)
    {
        float2 offset_1 = local_2 - kernelContext_9->u_0->gradient_0.xy;

#line 490
        bool beyond_0;



        if((kernelContext_9->u_0->gradient_0.z) > 0.0f)
        {

#line 494
            float _S73 = clamp(offset_1.x / kernelContext_9->u_0->gradient_0.z, -9.9999998430674944e+17f, 9.9999998430674944e+17f);

#line 494
            beyond_0 = false;

#line 494
            dx_2 = _S73;

#line 494
        }
        else
        {

#line 494
            beyond_0 = (offset_1.x) != 0.0f;

#line 494
            dx_2 = 0.0f;

#line 494
        }

#line 494
        float dy_3;
        if((kernelContext_9->u_0->gradient_0.w) > 0.0f)
        {

#line 495
            dy_3 = clamp(offset_1.y / kernelContext_9->u_0->gradient_0.w, -9.9999998430674944e+17f, 9.9999998430674944e+17f);

#line 495
        }
        else
        {

#line 495
            if((offset_1.y) != 0.0f)
            {

#line 495
                beyond_0 = true;

#line 495
            }

#line 495
            dy_3 = 0.0f;

#line 495
        }
        if(beyond_0)
        {

#line 496
            dx_2 = 9.9999998430674944e+17f;

#line 496
        }
        else
        {

#line 496
            dx_2 = min(sqrt(dx_2 * dx_2 + dy_3 * dy_3), 9.9999998430674944e+17f);

#line 496
        }

#line 496
        return dx_2;
    }
    float2 axis_2 = kernelContext_9->u_0->gradient_0.zw - kernelContext_9->u_0->gradient_0.xy;
    float len2_2 = dot(axis_2, axis_2);
    if(len2_2 <= 0.0f)
    {

#line 500
        dx_2 = 0.0f;

#line 500
    }
    else
    {

#line 500
        dx_2 = clamp(dot(local_2 - kernelContext_9->u_0->gradient_0.xy, axis_2) / len2_2, -9.9999998430674944e+17f, 9.9999998430674944e+17f);

#line 500
    }

#line 500
    return dx_2;
}


#line 511
float maskStopOpacity_0(int index_1, KernelContext_0 thread* kernelContext_10)
{
    int width_1 = int(kernelContext_10->u_0->colorB_0.x);
    int _S74 = index_1 % width_1;

#line 514
    int _S75 = int(kernelContext_10->u_0->colorB_0.y);

#line 514
    int _S76 = index_1 / width_1;

#line 514
    int3 _S77 = int3(_S74, _S75 + _S76, int(0));

#line 514
    return ((kernelContext_10->coverageTexture_0).read(vec<uint,2>(((_S77)).xy), uint(((_S77)).z)).x);
}


#line 505
float maskStopOffset_0(int index_2, KernelContext_0 thread* kernelContext_11)
{
    int width_2 = int(kernelContext_11->u_0->colorB_0.x);
    int _S78 = index_2 % width_2;

#line 508
    int _S79 = index_2 / width_2;

#line 508
    int3 _S80 = int3(_S78, _S79, int(0));

#line 508
    return ((kernelContext_11->coverageTexture_0).read(vec<uint,2>(((_S80)).xy), uint(((_S80)).z)).x);
}


#line 522
float maskOpacity_0(float t_2, KernelContext_0 thread* kernelContext_12)
{
    int count_0 = int(kernelContext_12->u_0->flags_0.w);
    if(t_2 != t_2)
    {

#line 525
        float _S81 = maskStopOpacity_0(count_0 - int(1), kernelContext_12);

#line 525
        return _S81;
    }

#line 525
    int low_0 = int(0);

#line 525
    int high_0 = count_0;


    for(;;)
    {

#line 528
        if(low_0 < high_0)
        {
        }
        else
        {

#line 528
            break;
        }
        int middle_0 = (low_0 + high_0) / int(2);

#line 530
        float _S82 = maskStopOffset_0(middle_0, kernelContext_12);
        if(_S82 <= t_2)
        {

#line 531
            low_0 = middle_0 + int(1);

#line 531
        }
        else
        {

#line 531
            high_0 = middle_0;

#line 531
        }

#line 528
    }

#line 533
    int at_0 = low_0 - int(1);
    if(at_0 < int(0))
    {

#line 534
        float _S83 = maskStopOpacity_0(int(0), kernelContext_12);

#line 534
        return _S83;
    }

#line 535
    int _S84 = count_0 - int(1);

#line 535
    if(at_0 == _S84)
    {

#line 535
        float _S85 = maskStopOpacity_0(_S84, kernelContext_12);

#line 535
        return _S85;
    }

#line 535
    float _S86 = maskStopOffset_0(at_0, kernelContext_12);

    int _S87 = at_0 + int(1);

#line 537
    float _S88 = maskStopOffset_0(_S87, kernelContext_12);

#line 537
    float _S89 = maskStopOpacity_0(at_0, kernelContext_12);

#line 537
    float _S90 = maskStopOpacity_0(_S87, kernelContext_12);


    return _S89 + (_S90 - _S89) * saturate((t_2 - _S86) / (_S88 - _S86));
}


#line 540
struct pixelOutput_7
{
    float4 output_8 [[color(0)]];
};


#line 551
[[fragment]] pixelOutput_7 opacity_mask_composite(float4 position_7 [[position]], DrawUniforms_0 constant* u_9 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_9 [[texture(0)]], texture2d<float, access::sample> colorTexture_9 [[texture(1)]], sampler textureSampler_9 [[sampler(0)]])
{

#line 551
    thread KernelContext_0 kernelContext_13;

#line 551
    (&kernelContext_13)->u_0 = u_9;

#line 551
    (&kernelContext_13)->coverageTexture_0 = coverageTexture_9;

#line 551
    (&kernelContext_13)->colorTexture_0 = colorTexture_9;

#line 551
    (&kernelContext_13)->textureSampler_0 = textureSampler_9;

    float2 pixel_5 = position_7.xy;

    float _S91 = pixel_5.x;

#line 555
    float _S92 = pixel_5.y;

#line 554
    float2 local_3 = float2(_S91 * u_9->inv0_0.x + _S92 * u_9->inv0_0.y + u_9->inv0_0.z, _S91 * u_9->inv1_0.x + _S92 * u_9->inv1_0.y + u_9->inv1_0.z);

#line 560
    float edge_0 = clamp(0.5f - sdRoundedRect_0(local_3 - u_9->rect_0.xy, u_9->rect_0.zw, float4(0.0f, 0.0f, 0.0f, 0.0f)) * u_9->inv0_0.w, 0.0f, 1.0f);
    if(edge_0 <= 0.0f)
    {

#line 561
        discard_fragment();

#line 561
    }

    int3 _S93 = int3(int2(pixel_5), int(0));

#line 563
    float4 texel_3 = (((&kernelContext_13)->colorTexture_0).read(vec<uint,2>(((_S93)).xy), uint(((_S93)).z)));
    if((texel_3.w) <= 0.0f)
    {

#line 564
        discard_fragment();

#line 564
    }

    float _S94 = (&kernelContext_13)->u_0->colorA_0.w * edge_0;

#line 566
    float _S95 = maskParameter_0(local_3, &kernelContext_13);

#line 566
    float _S96 = maskOpacity_0(_S95, &kernelContext_13);

#line 566
    float alpha_2 = _S94 * _S96;

#line 566
    float alpha_3;
    if(((&kernelContext_13)->u_0->flags_0.z) > 0.5f)
    {

#line 567
        alpha_3 = alpha_2 * clamp(0.5f - sdRoundedRect_0(pixel_5 - (&kernelContext_13)->u_0->clipRect_0.xy, (&kernelContext_13)->u_0->clipRect_0.zw, (&kernelContext_13)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 567
    }
    else
    {

#line 567
        alpha_3 = alpha_2;

#line 567
    }

#line 574
    if(!(alpha_3 > 0.0f))
    {

#line 574
        discard_fragment();

#line 574
    }

#line 574
    pixelOutput_7 _S97 = { texel_3 * float4(min(alpha_3, 1.0f))  };

    return _S97;
}

