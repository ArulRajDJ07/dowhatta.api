using DoWhatta.Platform.Entities;
using System.Collections.Generic;

namespace DoWhatta.API.Studio.Publishing.Models
{
    public class ApplicationContextSnapshotPayload
    {
        public Product? Product { get; set; }

        public List<ProductFeature> Features { get; set; } = new();

        public List<FeaturePage> Pages { get; set; } = new();

        public List<PageSection> Sections { get; set; } = new();

        public List<PageField> Fields { get; set; } = new();

        public List<ProductNavigation> Navigation { get; set; } = new();

        public List<EntityMetaModel> Entities { get; set; } = new();

        public List<EntityPropertyMetaModel> EntityProperties { get; set; } = new();
    }
}
